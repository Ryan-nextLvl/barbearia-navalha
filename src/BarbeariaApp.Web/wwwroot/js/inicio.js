// Roda antes da primeira pintura: decide se a página anima e se a abertura aparece.
// Fica em arquivo próprio porque a política de segurança proíbe scripts embutidos no HTML.
(function () {
  var html = document.documentElement;
  var escolha = null;
  var vista = false;
  try {
    escolha = localStorage.getItem('navalha-movimento');
    vista = sessionStorage.getItem('navalha-abertura') === '1';
  } catch (e) { }

  var sistemaPedeMenos = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  var movimento = escolha === 'ligado' || (escolha !== 'desligado' && !sistemaPedeMenos);
  html.classList.add(movimento ? 'motion' : 'calm');

  var repetir = /[?&]abertura\b/.test(location.search);
  if (movimento && (repetir || !vista)) html.classList.add('intro');
})();
