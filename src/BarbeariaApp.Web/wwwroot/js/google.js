let carregando;

function carregar() {
    carregando ??= new Promise((resolve, reject) => {
        const s = document.createElement('script');
        s.src = 'https://accounts.google.com/gsi/client';
        s.onload = resolve;
        s.onerror = () => { carregando = undefined; s.remove(); reject(new Error('Google indisponível')); };
        document.head.append(s);
    });
    return carregando;
}

export async function desenhar(alvo, clientId, componente) {
    await carregar();
    google.accounts.id.initialize({
        client_id: clientId,
        callback: r => componente.invokeMethodAsync('Receber', r.credential)
    });
    google.accounts.id.renderButton(alvo, { theme: 'filled_black', size: 'large', text: 'continue_with', locale: 'pt-BR', width: Math.min(alvo.clientWidth, 400) });
}
