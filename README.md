# Tiger Stream — P2P experimental

Página: https://ramongulartevargas.github.io/tiger-stream/

O GitHub hospeda somente a página e, futuramente, o download. O bot não recebe vídeo. O capturador envia diretamente a cada espectador por WebRTC. O upload cresce com o número de espectadores; nenhum vídeo de terceiros passa pelo administrador. PeerJS Cloud e STUN são serviços externos de sinalização e descoberta. Sem TURN: algumas redes não conseguem conectar.

## Teste Windows
1. Baixe o código em Code > Download ZIP e extraia tudo.
2. Windows 11 x64 recomendado, .NET 10 SDK.
3. Na pasta capture execute PREPARAR.bat. O script compila o aplicativo e baixa FFmpeg automaticamente (não é OBS).
4. Abra capture/dist/TigerStream.exe. Escolha uma janela, confirme a transmissão e clique em Assistir. Para áudio de navegador use Chrome separado e uma única aba.
5. Copie o convite para outro espectador. O aplicativo pode iniciar sem Discord, e fecha ao clicar Encerrar.
6. Escolha qualidade (240p a 1080p, 720p/60 padrão), FPS e áudio; Aplicar qualidade reinicia apenas os codificadores e pode causar uma breve pausa. Estatísticas RTP aproximadas.

## Bot
Node.js 22+. Na pasta bot, rode CONFIGURAR.bat e informe token e ID do servidor. Rode INICIAR.bat. Use /stream. Não envie o .env ao GitHub.
O link permanente pode ser colocado na descrição do bot e funciona mesmo com o bot offline, se GitHub Pages e a sinalização estiverem disponíveis.

## Publicação
Settings > Pages > Deploy from a branch > main > /docs > Save.
Actions contém uma rotina de compilação Windows. O executável ainda não foi publicado em Releases. A versão atual é experimental; o tamanho real, a compilação, o áudio, a conexão externa e a latência inferior a 1 segundo precisam ser comprovados. O download público só deve ser preparado após validar a captura e as licenças.
