# Test-game: Claude + Unity via MCP

Projeto de aprendizado. O usuário está aprendendo programação (JavaScript, React, NestJS, C#).
Responda em português e explique cada script C# que gerar.

Roadmap completo e histórico da instalação: `Roadmap Claude + Unity via MCP.pdf` (nesta pasta).
As páginas 5 e 6 trazem o progresso, os problemas já resolvidos e os próximos passos.

## Estado (10/12/2026)
- Unity 2022.3.20f1. Pacote `com.coplaydev.unity-mcp` instalado via `Packages/manifest.json` (#main).
- uv 0.13.14, Python 3.11.9/3.12.2 e Git estão OK. A janela MCP Setup mostra todos os requisitos em verde.
- Repositório: github.com/kelwinxd/honey-game (branch main).
- Fase 1 concluída: o MCP está conectado ao Claude Code e o teste do cubo passou (cubo apagado depois).
- Fase 2 (protótipo 2D) em andamento, em `Assets/Scenes/Prototipo2D.unity`. Etapas: cena com chão,
  personagem e câmera seguindo; PlayerController (andar e pular); coletável e score; inimigo e game over.
- Scripts do jogo em `Assets/Scripts` (assembly `Game`); testes Edit Mode em `Assets/Tests/EditMode`.

## Armadilhas deste computador
- Os certificados TLS são interceptados (provavelmente por um antivírus ou proxy). Já foram configurados:
  `git config --global http.sslBackend schannel` e a variável de usuário `UV_SYSTEM_CERTS=1`.
  Se aparecer outro erro de certificado, use o repositório de certificados do Windows; não desligue a verificação.
- Programas abertos antes de mudar o PATH ou variáveis de ambiente não enxergam a mudança.
  O Unity Hub fica na bandeja: para recarregar, feche pela bandeja (Quit), não só pela janela.
- winget: use `--source winget` (a fonte msstore falha).

## Regras de trabalho (do roadmap)
- Passos pequenos. Commit antes de mudanças grandes na cena.
- Um teste (Unity Test Framework) para cada mecânica nova, rodado antes de dizer que terminou.
- Nunca apagar assets ou cenas sem perguntar.
- Diga o que não conseguiu verificar (visual, game feel).
- Se a conexão com o Unity cair, pare e avise em vez de editar arquivos às cegas.
- Não mexer em C:\Users\Usuario\Myhoney-game (outro projeto, sem Git).
