// A tela de abertura fica visível até o servidor local avisar que está pronto.
// Em caso de falha, o aplicativo volta para esta página com ?erro=<mensagem>.
const erro = new URLSearchParams(location.search).get('erro');
if (erro) {
  document.getElementById('status').hidden = true;
  document.getElementById('mensagem').textContent = erro;
  document.getElementById('erro').hidden = false;
}
