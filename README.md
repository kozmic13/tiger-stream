# Tiger Stream — P2P experimental

O GitHub hospeda somente a página e os downloads. O bot não recebe vídeo. Cada espectador abre uma conexão WebRTC direta com o transmissor; portanto, o upload do transmissor cresce com o número de espectadores. Não há TURN configurado. Redes incompatíveis podem impedir a conexão.

## Publicação
Em Settings > Pages, selecione Deploy from a branch, main, /docs e Save.
Página: https://ramongulartevargas.github.io/tiger-stream/
Nunca publique o token do Discord.

## Bot
Requer Node.js 22+. Entre na pasta bot, execute CONFIGURAR.bat e INICIAR.bat.
O comando /stream abre a página estática. O convite de uma transmissão é criado pelo capturador e pode ser colado no Discord. O perfil do bot pode ter a URL permanente acima.

## Estado
Versão de desenvolvimento: a página e o bot estão disponíveis como código. O capturador nativo e a distribuição binária devem ser validados no Windows antes de uso público. Não há garantia de latência inferior a 1 s. O botão de download consulta os releases publicados, sem simular um arquivo existente.
