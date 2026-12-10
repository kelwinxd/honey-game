# Myhoney-game: jogo 3D de explorar a casa

Projeto principal do usuário, que está aprendendo programação (JavaScript, React, NestJS, C#).
Responda em português e explique cada script C# que gerar.

Roadmap e histórico da instalação do MCP: `Roadmap Claude + Unity via MCP.pdf` (nesta pasta, páginas 5 e 6).
O MCP foi instalado e testado primeiro no projeto de treino `C:\Users\Usuario\Test-game` (protótipo 2D),
que agora é só local, sem remote.

## O jogo
- 3D, exploração de uma casa: andar pela casa, achar objetos, interagir.
- Cena principal: `Assets/Scenes/casamyhoney.unity` (feita à mão pelo usuário; não apague nem reestruture sem perguntar).
- Starter Assets (First/Third Person Controller), Cinemachine, Input System e URP já estão no projeto.
- Ainda não existem scripts próprios. Coloque-os em `Assets/Scripts` e os testes em `Assets/Tests`.

## Estado (10/12/2026)
- Unity 2022.3.20f1. Pacote `com.coplaydev.unity-mcp` adicionado em `Packages/manifest.json` (#main).
- Repositório: github.com/kelwinxd/honey-game (branch main). Este projeto substituiu o conteúdo do Test-game
  no repo; o histórico anterior foi mantido.
- Falta, no Unity: Window > MCP for Unity > Configure (Claude Code) > Start Server. A configuração do
  Claude Code é por pasta: só vale em sessões abertas nesta pasta.
- Só um Unity com servidor MCP por vez (porta 8080). Feche o Test-game antes.

## Armadilhas deste computador
- Os certificados TLS são interceptados (provavelmente por um antivírus ou proxy). Já foram configurados:
  `git config --global http.sslBackend schannel` e a variável de usuário `UV_SYSTEM_CERTS=1`.
  Se aparecer outro erro de certificado, use o repositório de certificados do Windows; não desligue a verificação.
- Programas abertos antes de mudar o PATH ou variáveis de ambiente não enxergam a mudança.
  O Unity Hub fica na bandeja: para recarregar, feche pela bandeja (Quit).
- No app desktop, `/mcp` abre a tela de conectores. Para ver o UnityMCP, use `claude mcp get UnityMCP`.

## Regras de trabalho
- Passos pequenos. Commit antes de mudanças grandes na cena.
- Um teste (Unity Test Framework) para cada mecânica nova, rodado antes de dizer que terminou.
- Nunca apagar assets ou cenas sem perguntar.
- Diga o que não conseguiu verificar (visual, game feel).
- Se a conexão com o Unity cair, pare e avise em vez de editar arquivos às cegas.
