# O Outro Lado: etapas

Mecânica proposta em 13/12/2026. Por um vidro quebrado, a menina passa para a mesma casa,
de ponta-cabeça (o chão em cima, o teto embaixo) e escura, onde o Homem não entra.
Todo vidro da casa pode ser passagem:
espelhos, janelas e TV.

## Etapas
- [x] 1. Atravessar e voltar: imagem de ponta-cabeça, escuro, o Homem não a vê
- [x] 2. Vidro com três estados (inteiro, trincado, quebrado) em todos os vidros; jogar o ursinho quebra e chama o Homem
- [ ] 3. Perigo: barra de medo (ainda não existe no jogo), pilha 3x mais rápida, expulsão de volta
- [ ] 4. Os quatro momentos que ensinam: ver, atravessar, quebrar, usar sozinha (faltam o espelho do quarto do casal e as marcas da mãe)
- [ ] 5. O que só existe lá: números do cofre de ponta-cabeça, rastros da mãe, portas abertas, memórias
- [ ] 6. O Homem aprende: vigia o último vidro, tapa com tábuas (a proposta fala em noites, mas o jogo hoje tem duas chances: decidir)
- [ ] 7. Entidades: Menina do Espelho, Bonecos, Sombra do Teto

## Decisões técnicas
- **Uma casa só.** A cópia com escala X = -1 foi testada e funciona (400 raios iguais, nenhum aviso), mas
  duplicaria 205 peças e 140 scripts, com portas e itens para sincronizar. No lugar dela, a imagem é
  virada de ponta-cabeça na hora de desenhar, e o mouse vertical é trocado. As mãos dela continuam normais na tela.
- **Invertido é de ponta-cabeça** (decisão do autor em 13/12/2026), e não trocado de lado, como dizia a proposta.
- Como a casa é a mesma, uma porta que o Homem abre no lado real também se abre no Outro Lado, sozinha.
- O que for diferente lá (móveis flutuando, portas abertas) será ligado e desligado na travessia.

## Em aberto
- O Homem consegue entrar na noite 5?
- Estado inicial de cada vidro: os de agora são para experimentar; os definitivos vêm na etapa 4.
