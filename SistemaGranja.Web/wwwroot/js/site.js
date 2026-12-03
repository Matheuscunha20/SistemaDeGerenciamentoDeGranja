// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

// Campos decimais (peso, quantidade, preço): no padrão brasileiro o ponto separa milhar,
// então "12.5" seria lido como 125. Se a pessoa digitar um único ponto como decimal,
// troca por vírgula ao sair do campo: "12.5" vira "12,5".
// Com exatamente 3 dígitos depois do ponto ("1.250") é milhar no padrão brasileiro, e fica como está
// (exceto "0.125", que só pode ser decimal).
document.addEventListener('change', function (evento) {
    var campo = evento.target;
    if (!campo.matches || !campo.matches('input[inputmode="decimal"]')) return;

    var valor = campo.value.trim();
    if (/^-?(0\.\d+|\d+\.(\d{1,2}|\d{4,}))$/.test(valor)) {
        campo.value = valor.replace('.', ',');
    }
});

// Modo escuro: o botão com data-alternar-tema troca entre claro e escuro.
// A escolha fica salva neste aparelho; sem escolha, segue o tema do celular/computador.
document.addEventListener('click', function (evento) {
    var botao = evento.target.closest && evento.target.closest('[data-alternar-tema]');
    if (!botao) return;

    var raiz = document.documentElement;
    var novo = raiz.getAttribute('data-bs-theme') === 'dark' ? 'light' : 'dark';
    raiz.setAttribute('data-bs-theme', novo);
    try { localStorage.setItem('agroarca-tema', novo); } catch (e) { }

    var cor = document.querySelector('meta[name="theme-color"]');
    if (cor) cor.setAttribute('content', novo === 'dark' ? '#131B16' : '#1F3A26');
});

// Listas em cartões no celular: cada célula recebe o nome da sua coluna (data-rotulo),
// que o CSS mostra ao lado do valor. Vale para toda <table class="tabela-cartoes">.
document.querySelectorAll('table.tabela-cartoes').forEach(function (tabela) {
    var titulos = Array.prototype.map.call(tabela.querySelectorAll('thead th'), function (th) {
        return th.textContent.trim();
    });
    tabela.querySelectorAll('tbody tr').forEach(function (linha) {
        Array.prototype.forEach.call(linha.children, function (celula, indice) {
            if (!celula.hasAttribute('data-rotulo')) celula.setAttribute('data-rotulo', titulos[indice] || '');
        });
    });
});

// App instalável (PWA): registra o service worker e mostra "Instalar o app" quando o navegador permitir.
// Saiu da conta: apaga do aparelho a tela e a lista de animais do Modo campo
// (os registros ainda não enviados ficam guardados para quando a pessoa entrar de novo)
if (document.body.classList.contains('app-visitante')) {
    try { if (window.caches) caches.delete('agroarca-campo'); } catch (e) { }
    try {
        Object.keys(localStorage).forEach(function (k) { if (k.indexOf('agroarca-campo-dados:') === 0) localStorage.removeItem(k); });
    } catch (e) { }
}

if ('serviceWorker' in navigator) {
    window.addEventListener('load', function () {
        navigator.serviceWorker.register('/sw.js').catch(function () { /* sem PWA, o site funciona normal */ });
    });
}

var pedidoDeInstalacao = null;
window.addEventListener('beforeinstallprompt', function (evento) {
    evento.preventDefault();
    pedidoDeInstalacao = evento;
    document.querySelectorAll('[data-instalar-app]').forEach(function (item) { item.classList.remove('d-none'); });
});

document.addEventListener('click', function (evento) {
    var item = evento.target.closest && evento.target.closest('[data-instalar-app]');
    if (!item || !pedidoDeInstalacao) return;
    pedidoDeInstalacao.prompt();
    pedidoDeInstalacao.userChoice.finally(function () {
        pedidoDeInstalacao = null;
        document.querySelectorAll('[data-instalar-app]').forEach(function (i) { i.classList.add('d-none'); });
    });
});

window.addEventListener('appinstalled', function () {
    document.querySelectorAll('[data-instalar-app]').forEach(function (i) { i.classList.add('d-none'); });
});

// Cartões que a pessoa pode esconder (ex.: "Primeiros passos"): lembra a escolha neste aparelho
(function () {
    function oculto(chave) { try { return localStorage.getItem('agroarca-oculto-' + chave) === '1'; } catch (e) { return false; } }
    document.querySelectorAll('[data-ocultavel]').forEach(function (el) {
        if (oculto(el.getAttribute('data-ocultavel'))) el.remove();
    });
    document.addEventListener('click', function (e) {
        var botao = e.target.closest && e.target.closest('[data-ocultar]');
        if (!botao) return;
        var chave = botao.getAttribute('data-ocultar');
        try { localStorage.setItem('agroarca-oculto-' + chave, '1'); } catch (erro) { }
        var alvo = document.querySelector('[data-ocultavel="' + chave + '"]');
        if (alvo) alvo.remove();
    });
})();
