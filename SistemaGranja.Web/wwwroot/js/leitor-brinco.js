// Leitor de brinco pela câmera do celular (código de barras ou QR code).
// Usa o leitor do próprio navegador (BarcodeDetector: Chrome no Android, Edge...).
// Botões com data-ler-brinco="#campo" abrem a câmera e preenchem o campo com o código lido.
(function () {
    var modalEl = document.getElementById('leitorBrinco');
    if (!modalEl) return;
    var video = document.getElementById('leitorVideo');
    var mensagem = document.getElementById('leitorMensagem');
    var modal = null, fluxo = null, timer = null, destino = null, detector = null;

    var suportado = 'BarcodeDetector' in window && navigator.mediaDevices && navigator.mediaDevices.getUserMedia;

    function parar() {
        if (timer) { clearInterval(timer); timer = null; }
        if (fluxo) { fluxo.getTracks().forEach(function (t) { t.stop(); }); fluxo = null; }
        video.srcObject = null;
    }

    function preencher(codigo) {
        if (!destino) return;
        destino.value = codigo;
        destino.dispatchEvent(new Event('input', { bubbles: true }));
        destino.dispatchEvent(new Event('change', { bubbles: true }));
        if (navigator.vibrate) navigator.vibrate(80);
        if (destino.form && destino.hasAttribute('data-enviar-ao-ler')) destino.form.submit();
    }

    async function abrir(campo) {
        destino = campo;
        modal = modal || new bootstrap.Modal(modalEl);
        modal.show();
        if (!suportado) {
            mensagem.textContent = 'Este navegador não lê códigos pela câmera. Digite o brinco (no Android, use o Chrome).';
            return;
        }
        try {
            var formatos = await BarcodeDetector.getSupportedFormats();
            detector = new BarcodeDetector({ formats: formatos });
            fluxo = await navigator.mediaDevices.getUserMedia({ video: { facingMode: 'environment' }, audio: false });
            video.srcObject = fluxo;
            await video.play();
            mensagem.textContent = 'Aponte a câmera para o código de barras ou QR code do brinco.';
            timer = setInterval(async function () {
                try {
                    var codigos = await detector.detect(video);
                    if (codigos.length > 0) {
                        var valor = (codigos[0].rawValue || '').trim();
                        if (valor) { parar(); modal.hide(); preencher(valor); }
                    }
                } catch (e) { /* quadro sem código */ }
            }, 300);
        } catch (e) {
            mensagem.textContent = 'Não foi possível abrir a câmera. Confira a permissão do navegador ou digite o brinco.';
        }
    }

    modalEl.addEventListener('hidden.bs.modal', parar);
    document.addEventListener('click', function (e) {
        var botao = e.target.closest && e.target.closest('[data-ler-brinco]');
        if (!botao) return;
        e.preventDefault();
        var campo = document.querySelector(botao.getAttribute('data-ler-brinco'));
        if (campo) abrir(campo);
    });
})();
