//! Ciclo de vida do servidor local (nexus-server) como processo filho do aplicativo.
//!
//! O servidor recebe o PID deste processo (`--parent-pid`) e se encerra sozinho, de forma
//! ordenada, quando o aplicativo fecha ou falha. Ele avisa que está pronto imprimindo
//! `NEXUS_READY <url>` na saída padrão; só então a janela troca a tela de abertura pela mesa.

use std::collections::VecDeque;
use std::io::{BufRead, BufReader, Read};
use std::path::{Path, PathBuf};
use std::process::{Child, Command, Stdio};
use std::sync::atomic::{AtomicBool, Ordering};
use std::sync::{Arc, Mutex};
use std::thread;

use tauri::{AppHandle, Manager, Url, WebviewWindow};

const READY_PREFIX: &str = "NEXUS_READY ";
const STDERR_TAIL: usize = 12;

#[cfg(windows)]
const SERVER_EXE: &str = "nexus-server.exe";
#[cfg(not(windows))]
const SERVER_EXE: &str = "nexus-server";

/// Estado guardado pelo Tauri enquanto o aplicativo roda.
struct ServerState {
    child: Mutex<Option<Child>>,
    exiting: Arc<AtomicBool>,
}

/// Pasta do servidor publicado: `NEXUS_SERVER_DIR` (desenvolvimento) ou os recursos do aplicativo.
fn server_dir(app: &AppHandle) -> Result<PathBuf, String> {
    if let Ok(dir) = std::env::var("NEXUS_SERVER_DIR") {
        return Ok(PathBuf::from(dir));
    }
    app.path()
        .resource_dir()
        .map(|dir| dir.join("server"))
        .map_err(|e| format!("Pasta de recursos indisponível: {e}"))
}

pub fn start(app: &AppHandle, window: WebviewWindow) {
    let exiting = Arc::new(AtomicBool::new(false));
    app.manage(ServerState { child: Mutex::new(None), exiting: exiting.clone() });

    let dir = match server_dir(app) {
        Ok(dir) => dir,
        Err(message) => return show_error(&window, &message),
    };

    let mut child = match spawn(&dir) {
        Ok(child) => child,
        Err(message) => return show_error(&window, &message),
    };

    let stdout = child.stdout.take();
    let stderr = child.stderr.take();
    if let Some(state) = app.try_state::<ServerState>() {
        *state.child.lock().unwrap() = Some(child);
    }

    let errors = Arc::new(Mutex::new(VecDeque::with_capacity(STDERR_TAIL)));
    if let Some(stderr) = stderr {
        let errors = errors.clone();
        thread::spawn(move || collect_tail(stderr, &errors));
    }

    if let Some(stdout) = stdout {
        thread::spawn(move || watch_stdout(stdout, window, errors, exiting));
    }
}

fn spawn(dir: &Path) -> Result<Child, String> {
    let exe = dir.join(SERVER_EXE);
    if !exe.exists() {
        return Err(format!("Servidor local não encontrado em {}.", exe.display()));
    }

    let mut command = Command::new(&exe);
    command
        .current_dir(dir)
        .arg("--parent-pid")
        .arg(std::process::id().to_string())
        .arg("--web-root")
        .arg(dir.join("wwwroot"))
        .stdin(Stdio::null())
        .stdout(Stdio::piped())
        .stderr(Stdio::piped());

    #[cfg(windows)]
    {
        use std::os::windows::process::CommandExt;
        const CREATE_NO_WINDOW: u32 = 0x0800_0000;
        command.creation_flags(CREATE_NO_WINDOW);
    }

    command
        .spawn()
        .map_err(|e| format!("Não foi possível iniciar o servidor local: {e}"))
}

/// Lê a saída até o fim: além de detectar a linha de prontidão, evita que o
/// buffer do pipe encha e trave o servidor quando ele escreve logs.
fn watch_stdout(
    stdout: impl Read,
    window: WebviewWindow,
    errors: Arc<Mutex<VecDeque<String>>>,
    exiting: Arc<AtomicBool>,
) {
    let mut ready = false;
    for line in BufReader::new(stdout).lines().map_while(Result::ok) {
        if ready {
            continue;
        }
        if let Some(address) = line.trim().strip_prefix(READY_PREFIX) {
            match Url::parse(address) {
                Ok(url) => {
                    ready = true;
                    let _ = window.navigate(url);
                }
                Err(e) => show_error(&window, &format!("Endereço inválido informado pelo servidor: {e}")),
            }
        }
    }

    if exiting.load(Ordering::SeqCst) {
        return;
    }

    let detail = errors.lock().map(|e| e.iter().cloned().collect::<Vec<_>>().join("\n")).unwrap_or_default();
    let message = if ready {
        "O servidor local foi encerrado inesperadamente.".to_string()
    } else if detail.contains("address already in use") || detail.contains("10048") {
        "A porta do servidor já está em uso. Feche outro Nexus Tabletop aberto ou altere a porta nas configurações.".to_string()
    } else {
        "O servidor local não conseguiu iniciar.".to_string()
    };
    show_error(&window, &if detail.is_empty() { message } else { format!("{message}\n\n{detail}") });
}

fn collect_tail(stream: impl Read, tail: &Mutex<VecDeque<String>>) {
    for line in BufReader::new(stream).lines().map_while(Result::ok) {
        if let Ok(mut tail) = tail.lock() {
            if tail.len() == STDERR_TAIL {
                tail.pop_front();
            }
            tail.push_back(line);
        }
    }
}

/// Volta para a tela de abertura, que exibe a mensagem recebida pela query string.
fn show_error(window: &WebviewWindow, message: &str) {
    #[cfg(windows)]
    const SPLASH: &str = "http://tauri.localhost/index.html";
    #[cfg(not(windows))]
    const SPLASH: &str = "tauri://localhost/index.html";

    if let Ok(url) = Url::parse_with_params(SPLASH, &[("erro", message)]) {
        let _ = window.navigate(url);
    }
}

/// Ao sair, apenas marca o encerramento: o servidor percebe o fim do processo pai
/// (`--parent-pid`) e desliga sozinho, fechando o banco de forma ordenada.
pub fn shutdown(app: &AppHandle) {
    if let Some(state) = app.try_state::<ServerState>() {
        state.exiting.store(true, Ordering::SeqCst);
        state.child.lock().unwrap().take();
    }
}
