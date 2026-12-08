// Movimento do Navalha & Cia: abertura do poste, entradas, contadores e o botão do rodapé.
// Não depende do Blazor: observa o que ele desenha no #app. Sem este script, tudo aparece parado.
(function () {
  var html = document.documentElement;
  var app = document.getElementById('app');
  html.classList.add('vivo');

  // ---------- Abertura ----------
  var abertura = document.querySelector('[data-abertura]');
  var MINIMO = 1900; // tempo da sequência do poste, em ms

  function blazorPronto() {
    return app && !app.querySelector('.carregando');
  }

  function encerrarAbertura() {
    if (!abertura || abertura.classList.contains('sai')) return;
    try { sessionStorage.setItem('navalha-abertura', '1'); } catch (e) { }
    if (/[?&]abertura\b/.test(location.search)) history.replaceState(null, '', location.pathname);
    abertura.classList.add('sai');
    setTimeout(function () {
      html.classList.remove('intro');
      abertura.remove();
      if (observador) document.querySelectorAll('[data-entra]:not([data-visto])').forEach(function (el) {
        observador.unobserve(el);
        observador.observe(el);
      });
    }, 460);
  }

  if (abertura && html.classList.contains('intro')) {
    var inicio = performance.now();
    var aguardar = function () {
      if (performance.now() - inicio >= MINIMO && blazorPronto()) encerrarAbertura();
      else requestAnimationFrame(aguardar);
    };
    requestAnimationFrame(aguardar);
    abertura.addEventListener('click', encerrarAbertura);
    document.addEventListener('keydown', function (e) { if (e.key === 'Escape') encerrarAbertura(); });
  } else if (abertura) {
    abertura.remove();
  }

  // ---------- Entradas ----------
  var vistos = new WeakSet();
  var observador = 'IntersectionObserver' in window
    ? new IntersectionObserver(function (itens) {
      itens.forEach(function (i) {
        if (!i.isIntersecting || html.classList.contains('intro')) return;
        i.target.setAttribute('data-visto', '');
        observador.unobserve(i.target);
      });
    }, { rootMargin: '0px 0px -8% 0px' })
    : null;

  function prepararEntradas(raiz) {
    var grupos = new Map();
    raiz.querySelectorAll('[data-entra]').forEach(function (el) {
      if (vistos.has(el)) return;
      vistos.add(el);
      // Irmãos entram em cascata, com atraso limitado para listas longas não demorarem.
      var pai = el.parentElement;
      var n = grupos.get(pai) || 0;
      grupos.set(pai, n + 1);
      el.style.setProperty('--ordem', Math.min(n, 6));
      if (observador) observador.observe(el);
      else el.setAttribute('data-visto', '');
    });
  }

  // ---------- Contadores ----------
  var formatos = {
    moeda: function (v) { return 'R$ ' + v.toFixed(2).replace('.', ',').replace(/\B(?=(\d{3})+(?!\d))/g, '.'); },
    inteiro: function (v) { return String(Math.round(v)); }
  };
  var ultimos = new WeakMap();

  // O Blazor guarda referência ao nó de texto: trocar o nó quebraria as próximas atualizações.
  function escrever(el, texto) {
    var no = el.firstChild;
    if (no && no.nodeType === 3 && !no.nextSibling) no.nodeValue = texto;
  }

  function contar(el) {
    var alvo = parseFloat(el.getAttribute('data-contar'));
    if (isNaN(alvo)) return;
    var formato = formatos[el.getAttribute('data-formato')] || formatos.inteiro;
    var de = ultimos.has(el) ? ultimos.get(el) : 0;
    ultimos.set(el, alvo);
    if (!html.classList.contains('motion') || de === alvo) return;

    var t0 = performance.now();
    var duracao = 700;
    (function passo(agora) {
      var p = Math.min(1, (agora - t0) / duracao);
      var suave = 1 - Math.pow(2, -10 * p); // desacelera como algo que assenta
      escrever(el, formato(de + (alvo - de) * (p === 1 ? 1 : suave)));
      if (p < 1 && el.isConnected) requestAnimationFrame(passo);
    })(t0);
  }

  function prepararContadores(raiz) {
    raiz.querySelectorAll('[data-contar]').forEach(function (el) {
      if (ultimos.has(el) && ultimos.get(el) === parseFloat(el.getAttribute('data-contar'))) return;
      contar(el);
    });
  }

  function examinar() {
    prepararEntradas(document);
    prepararContadores(document);
  }

  if (app && 'MutationObserver' in window) {
    var agendado = false;
    new MutationObserver(function () {
      if (agendado) return;
      agendado = true;
      requestAnimationFrame(function () { agendado = false; examinar(); });
    }).observe(app, { childList: true, subtree: true, attributes: true, attributeFilter: ['data-contar'] });
  }
  examinar();

  // ---------- Botões do rodapé ----------
  document.addEventListener('click', function (e) {
    var alvo = e.target.closest('[data-movimento], [data-rever-abertura]');
    if (!alvo) return;

    if (alvo.hasAttribute('data-rever-abertura')) {
      try { localStorage.setItem('navalha-movimento', 'ligado'); } catch (err) { }
      location.href = '/?abertura';
      return;
    }

    var ligar = !html.classList.contains('motion');
    try { localStorage.setItem('navalha-movimento', ligar ? 'ligado' : 'desligado'); } catch (err) { }
    // O que já está na tela continua visível ao ligar: só o que entrar depois anima.
    document.querySelectorAll('[data-entra]').forEach(function (el) { el.setAttribute('data-visto', ''); });
    html.classList.toggle('motion', ligar);
    html.classList.toggle('calm', !ligar);
  });
})();
