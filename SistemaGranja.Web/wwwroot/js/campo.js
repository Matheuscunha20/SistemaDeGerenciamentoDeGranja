// Modo campo: registros guardados no celular (localStorage) e enviados quando há internet
(function () {
    var raiz = document.getElementById('campo');
    if (!raiz) return;

    var token = raiz.getAttribute('data-token');
    var usuario = raiz.getAttribute('data-usuario') || 'anonimo';
    var CHAVE_DADOS = 'agroarca-campo-dados:' + usuario;
    var CHAVE_FILA = 'agroarca-campo-fila:' + usuario;

    var el = function (id) { return document.getElementById(id); };
    var form = el('campoFormulario'), brinco = el('campoBrinco'), info = el('campoAnimalInfo');
    var peso = el('campoPeso'), vacina = el('campoVacina'), dose = el('campoDose'), data = el('campoData');
    var lista = el('campoListaAnimais'), filaEl = el('campoFila'), mensagem = el('campoMensagem');
    var aba = 'pesagem', enviando = false;

    function ler(chave, padrao) { try { return JSON.parse(localStorage.getItem(chave)) || padrao; } catch (e) { return padrao; } }
    function gravar(chave, valor) { try { localStorage.setItem(chave, JSON.stringify(valor)); return true; } catch (e) { return false; } }

    var dados = ler(CHAVE_DADOS, { animais: [], vacinas: [], geradoEm: null });
    var fila = ler(CHAVE_FILA, []);

    function hojeIso() {
        var d = new Date();
        return d.getFullYear() + '-' + String(d.getMonth() + 1).padStart(2, '0') + '-' + String(d.getDate()).padStart(2, '0');
    }
    function numero(texto) {
        var v = String(texto || '').trim();
        if (v.indexOf(',') !== -1) v = v.replace(/\./g, '').replace(',', '.');
        var n = parseFloat(v);
        return isNaN(n) ? null : n;
    }
    function formatar(n) { return Number(n).toLocaleString('pt-BR', { maximumFractionDigits: 1 }); }
    function dataBr(iso) { var p = iso.split('-'); return p[2] + '/' + p[1]; }
    function aviso(texto, tipo) { mensagem.className = 'px-3 pb-3 small text-' + (tipo || 'muted'); mensagem.textContent = texto; }

    function animalPeloBrinco(texto) {
        var t = String(texto || '').trim().toLowerCase();
        if (!t) return null;
        return dados.animais.find(function (a) { return a.tag.toLowerCase() === t; }) || null;
    }

    function montarListas() {
        lista.innerHTML = '';
        dados.animais.forEach(function (a) {
            var o = document.createElement('option');
            o.value = a.tag;
            o.label = [a.nome, a.lote].filter(Boolean).join(' · ');
            lista.appendChild(o);
        });
        var atual = vacina.value;
        vacina.innerHTML = '<option value="">Selecione...</option>';
        dados.vacinas.forEach(function (v) {
            var o = document.createElement('option');
            o.value = v.id; o.textContent = v.nome; o.dataset.dose = v.dose || '';
            vacina.appendChild(o);
        });
        vacina.value = atual;
        el('campoAtualizado').textContent = dados.geradoEm
            ? 'Lista de ' + dados.animais.length + ' animais de ' + new Date(dados.geradoEm).toLocaleString('pt-BR', { day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit' })
            : 'Abra com internet uma vez para baixar a lista de animais';
    }

    function mostrarAnimal() {
        var a = animalPeloBrinco(brinco.value);
        if (!brinco.value.trim()) { info.textContent = ''; info.className = 'form-text'; return; }
        if (!a) { info.textContent = 'Brinco não encontrado na lista deste celular.'; info.className = 'form-text text-danger'; return; }
        info.className = 'form-text text-success-emphasis';
        info.textContent = [a.nome, a.lote ? 'lote ' + a.lote : null, a.peso > 0 ? 'último peso ' + formatar(a.peso) + ' kg' : null].filter(Boolean).join(' · ') || 'Animal encontrado';
    }

    function trocarAba(nova) {
        aba = nova;
        document.querySelectorAll('[data-campo-aba]').forEach(function (b) { b.classList.toggle('active', b.getAttribute('data-campo-aba') === nova); });
        document.querySelectorAll('[data-campo-so]').forEach(function (c) { c.classList.toggle('d-none', c.getAttribute('data-campo-so') !== nova); });
    }

    function mostrarFila() {
        var pendentes = fila.filter(function (r) { return !r.erro; }).length;
        el('campoPendentes').textContent = pendentes === 1 ? '1 registro aguardando envio' : pendentes + ' registros aguardando envio';
        filaEl.innerHTML = '';
        if (fila.length === 0) {
            filaEl.innerHTML = '<li class="text-muted">Nada aguardando envio.</li>';
            return;
        }
        fila.slice().reverse().forEach(function (r) {
            var li = document.createElement('li');
            var selo = document.createElement('span');
            selo.className = 'selo lista-painel-data ' + (r.erro ? 'selo-perigo' : 'selo-atencao');
            selo.textContent = r.erro ? 'Erro' : 'Aguardando';
            var texto = document.createElement('span');
            texto.className = 'lista-painel-texto';
            var titulo = document.createElement('span');
            titulo.className = 'fw-semibold';
            titulo.textContent = r.tag + ' · ' + (r.tipo === 'pesagem' ? formatar(r.pesoKg) + ' kg' : r.vacinaNome);
            var detalhe = document.createElement('span');
            detalhe.className = 'small ' + (r.erro ? 'text-danger-emphasis' : 'text-muted');
            detalhe.textContent = dataBr(r.data) + (r.erro ? ' · ' + r.erro : '');
            texto.appendChild(titulo); texto.appendChild(detalhe);
            li.appendChild(selo); li.appendChild(texto);
            if (r.erro) {
                var descartar = document.createElement('button');
                descartar.type = 'button';
                descartar.className = 'btn btn-sm btn-outline-secondary';
                descartar.textContent = 'Descartar';
                descartar.addEventListener('click', function () {
                    fila = fila.filter(function (x) { return x.idLocal !== r.idLocal; });
                    gravar(CHAVE_FILA, fila); mostrarFila();
                });
                li.appendChild(descartar);
            }
            filaEl.appendChild(li);
        });
    }

    function mostrarConexao() {
        var badge = el('campoConexao');
        badge.className = 'badge ' + (navigator.onLine ? 'bg-success' : 'bg-secondary');
        badge.textContent = navigator.onLine ? 'Com internet' : 'Sem internet';
    }

    async function atualizarDados() {
        if (!navigator.onLine) return;
        try {
            var resposta = await fetch('/Campo/Dados', { credentials: 'same-origin', headers: { 'Accept': 'application/json' } });
            if (!resposta.ok || resposta.redirected || (resposta.headers.get('content-type') || '').indexOf('json') === -1) return;
            dados = await resposta.json();
            gravar(CHAVE_DADOS, dados);
            montarListas(); mostrarAnimal();
        } catch (e) { /* sem conexão: usa a lista guardada */ }
    }

    async function enviar() {
        var pendentes = fila.filter(function (r) { return !r.erro; });
        if (enviando || pendentes.length === 0 || !navigator.onLine) return;
        enviando = true;
        aviso('Enviando...', 'muted');
        try {
            var resposta = await fetch('/Campo/Sincronizar', {
                method: 'POST',
                credentials: 'same-origin',
                headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
                body: JSON.stringify(pendentes)
            });
            if (resposta.status === 400 || resposta.redirected || (resposta.headers.get('content-type') || '').indexOf('json') === -1) {
                aviso('Sua sessão expirou. Entre de novo (com internet) e abra o Modo campo: os registros continuam guardados.', 'danger');
                return;
            }
            if (!resposta.ok) { aviso('O sistema não respondeu. Tentaremos de novo em instantes.', 'warning'); return; }
            var resultados = await resposta.json();
            var enviados = 0;
            resultados.forEach(function (r) {
                var item = fila.find(function (x) { return x.idLocal === r.idLocal; });
                if (!item) return;
                if (r.ok) { enviados++; fila = fila.filter(function (x) { return x.idLocal !== r.idLocal; }); }
                else if (!r.tentarDeNovo) item.erro = r.erro || 'Registro recusado.';
            });
            gravar(CHAVE_FILA, fila);
            aviso(enviados > 0 ? enviados + ' registro(s) enviado(s) para o sistema.' : 'Nenhum registro enviado.', enviados > 0 ? 'success' : 'muted');
            if (enviados > 0) atualizarDados();
        } catch (e) {
            aviso('Sem conexão agora. Os registros ficam guardados e serão enviados depois.', 'muted');
        } finally {
            enviando = false;
            mostrarFila();
        }
    }

    form.addEventListener('submit', function (e) {
        e.preventDefault();
        var a = animalPeloBrinco(brinco.value);
        if (!a) { aviso('Escolha um brinco da lista.', 'danger'); brinco.focus(); return; }
        var registro = {
            idLocal: Date.now().toString(36) + Math.random().toString(36).slice(2, 8),
            tipo: aba, animalId: a.id, tag: a.tag, data: data.value || hojeIso(), erro: null
        };
        if (aba === 'pesagem') {
            var kg = numero(peso.value);
            if (!kg || kg <= 0 || kg > 5000) { aviso('Informe um peso válido.', 'danger'); peso.focus(); return; }
            registro.pesoKg = kg;
            a.peso = kg; gravar(CHAVE_DADOS, dados);
        } else {
            if (!vacina.value) { aviso('Escolha a vacina.', 'danger'); vacina.focus(); return; }
            registro.tipoVacinaId = parseInt(vacina.value, 10);
            registro.vacinaNome = vacina.options[vacina.selectedIndex].textContent;
            registro.dose = dose.value;
        }
        fila.push(registro);
        if (!gravar(CHAVE_FILA, fila)) { aviso('Não foi possível guardar no celular (memória cheia ou navegação anônima).', 'danger'); fila.pop(); return; }
        aviso('Guardado: ' + a.tag + (aba === 'pesagem' ? ' · ' + formatar(registro.pesoKg) + ' kg' : ' · ' + registro.vacinaNome), 'success');
        brinco.value = ''; peso.value = ''; info.textContent = '';
        brinco.focus();
        mostrarFila();
        enviar();
    });

    vacina.addEventListener('change', function () {
        var o = vacina.options[vacina.selectedIndex];
        if (o && o.dataset.dose && !dose.value) dose.value = o.dataset.dose;
    });
    brinco.addEventListener('input', mostrarAnimal);
    brinco.addEventListener('change', mostrarAnimal);
    document.querySelectorAll('[data-campo-aba]').forEach(function (b) {
        b.addEventListener('click', function () { trocarAba(b.getAttribute('data-campo-aba')); });
    });
    el('campoEnviar').addEventListener('click', function () { if (!navigator.onLine) aviso('Sem internet agora.', 'muted'); enviar(); });
    window.addEventListener('online', function () { mostrarConexao(); atualizarDados(); enviar(); });
    window.addEventListener('offline', mostrarConexao);
    setInterval(enviar, 60000);

    data.value = hojeIso();
    data.max = hojeIso();
    mostrarConexao(); montarListas(); mostrarFila();
    atualizarDados().then(enviar);
})();
