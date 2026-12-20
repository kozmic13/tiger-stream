# Tiger Stream — P2P experimental

Página: https://kozmic13.github.io/tiger-stream/

## Para quem transmite (Windows 11 x64)
A distribuição portátil terá TigerStream.exe na raiz do ZIP. Extraia em uma pasta definitiva e abra o executável uma vez para registrar o protocolo tigerstream:// no Windows. Depois, o botão Iniciar transmissão na página abre o aplicativo registrado (o navegador pode pedir confirmação). A página aguarda uma confirmação temporária por sinalização e oferece o download se ela não chegar; isso não prova que o aplicativo foi excluído. Se mover o EXE, abra-o novamente para registrar o novo caminho. Não há serviço residente, inicialização automática nem captura sem confirmação. Encerrar a transmissão fecha o aplicativo. Não use o botão Code > Download ZIP: ele baixa código-fonte, não o aplicativo. Não é necessário instalar .NET SDK, Node.js, OBS nem executar CMD. O motor FFmpeg é baixado da distribuição oficial na primeira transmissão, após autorização na interface, e armazenado localmente. O arquivo pode ser grande; o tamanho será informado durante o download. O Release público de teste será identificado como experimental; use somente para validação, não como versão estável.

## Para quem assiste
Abra o convite no navegador. Nenhum download de aplicativo. O bot não recebe vídeo; cada espectador recebe uma conexão direta do transmissor. O upload do transmissor aumenta com os espectadores. PeerJS e STUN são serviços externos de sinalização e descoberta; sem TURN, algumas redes não conectam.

## Teste de desenvolvimento
Acesse Actions > Compilar Tiger Stream Windows. Quando uma execução terminar com sucesso, baixe o artefato TigerStream_Portatil e extraia. Abra TigerStream.exe, selecione uma janela, confirme e clique Assistir. Use Chrome separado com uma única aba para áudio de navegador. A resolução pode ser alterada via Aplicar qualidade (pode haver breve pausa). Estatísticas RTP aproximadas. Captura, áudio, reprodução WebRTC e latência inferior a 1 segundo ainda precisam ser testados no Windows. Não confunda artefato de teste com versão estável.

## Apenas para o administrador do bot
Node.js 22+. Na pasta bot, rode CONFIGURAR.bat, informe token e ID do servidor e execute INICIAR.bat. O comando /stream abre a página. Não publique o .env. O link permanente do perfil funciona mesmo com o bot offline, se Pages e sinalização estiverem disponíveis. O capturador é independente.

## Desenvolvimento
capture/PREPARAR.bat é exclusivo de desenvolvimento e não faz parte do pacote portátil. GitHub Actions compila o aplicativo autocontido. A publicação de teste deve ser explícita. Valide o funcionamento antes de divulgar como estável.
