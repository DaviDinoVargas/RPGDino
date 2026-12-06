// Sem console em builds de produção.
#![cfg_attr(not(debug_assertions), windows_subsystem = "windows")]

mod server;

use tauri::{Manager, RunEvent, WebviewUrl, WebviewWindowBuilder};

const MAIN_WINDOW: &str = "principal";

fn main() {
    let app = tauri::Builder::default()
        // Um segundo clique no atalho traz a janela existente em vez de subir outro servidor na mesma porta.
        .plugin(tauri_plugin_single_instance::init(|app, _args, _cwd| {
            if let Some(window) = app.get_webview_window(MAIN_WINDOW) {
                let _ = window.unminimize();
                let _ = window.set_focus();
            }
        }))
        .setup(|app| {
            let window = WebviewWindowBuilder::new(app, MAIN_WINDOW, WebviewUrl::App("index.html".into()))
                .title("Nexus Tabletop")
                .inner_size(1280.0, 820.0)
                .min_inner_size(960.0, 640.0)
                .center()
                .build()?;

            server::start(app.handle(), window);
            Ok(())
        })
        .build(tauri::generate_context!())
        .expect("falha ao iniciar o Nexus Tabletop");

    app.run(|handle, event| {
        if let RunEvent::Exit = event {
            server::shutdown(handle);
        }
    });
}
