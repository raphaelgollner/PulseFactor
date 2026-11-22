# PulseFactor — Backlog

Ideias e ajustes combinados que ainda não entraram no jogo.

## Plataformas de pouso estilo Elite (pedido em 2026-10-31, não prioritário)
Referência: print de "PAD 04" do Elite Dangerous (enviado no chat).
- Faixas laranja nas laterais e cantoneiras marcando a área de pouso.
- Número **pintado** na borda da plataforma: `01`, `02`, … `07` (sem P/M/G; sem holograma do tamanho).
- Ao pedir docagem: mensagem em destaque (topo em 3ª pessoa / painel central no cockpit):
  "Solicitação de pouso recebida e permissão concedida. Por favor, dirija-se até a doca 0X."
- Número **holográfico** só sobre a doca autorizada (junto com a seta azul); as outras não mostram holograma.
- Ao pousar: tela "Bem-vindo à <nome da estação>" (~2 s) e só depois o terminal da estação.

## Outros pendentes já combinados
- Jump gates: fila/custo/visual detalhado (ver design §9.2).
- Relação fabricantes × corporações (quem vende o quê).
- Posição dos encaixes de arma em cada nave.
- Lore e nomes finais das corporações.

## Ajustes menores da revisão final (2026-10-31)
- Erro de conteúdo dos piratas aborta o carregamento do setor (gates são criados depois dos campos).
- Segurar W enquanto a dobra aquece já pula para o nível 2.
- Patrulha pirata confere chegada ao waypoint com posição do quadro anterior.
- Alocações de memória por quadro (HUD, registros de alvos).
- Materiais, malhas e texturas não são liberados ao trocar de setor.
- Texto "PT / EN" fixo no terminal.
- Passos de quantidade no terminal (10 → 1 → 11); mensagem de compra mostra créditos no modo de teste.
- Proxies de corpos celestes podem se sobrepor na ordem errada (lua dentro do planeta).
- Mensagem de "saída de emergência" quando o alerta só cancela o aquecimento.
- Bloqueio de massa não é rechecado durante o aquecimento da dobra.
- Rotação da estação usa a posição interpolada da nave.
- Lacunas de teste: gerador sem cockpit/cauda/asa; caminho de autorização perdida.
- Economia: naves comerciais NPC compram/vendem e mexem nos estoques das estações (hoje só o jogador mexe).
- Economia: entregas de contratos também abastecem o estoque da estação de destino.
- Estaleiro: transferir nave guardada para outra estação (com custo e tempo); vender nave; reembolso parcial de peça trocada.
- Estaleiro: naves G e customização de peças M (hoje só cor).
- Fase de combate: módulos (gerador, escudo, casco, motor, carga, scanner) em 3 tiers e skills, comprados/instalados só em estaleiros.
- Câmera em terceira pessoa ao entrar no estaleiro (GDD §5.3) — hoje a prévia é uma imagem 3D no terminal.
- Estações piratas em setores sem controle de corporação nem da Federação.
- Smoosh: droga ilegal, comprada e vendida a preço alto em estações piratas.
- Painel central como chat da história (a abertura da Sable já usa esse espaço; o radar volta ao terminar).
- Remover do `PrimitiveBlockFactory` os construtores das naves antigas de blocos (hoje sem uso) e os testes de troca de peças, se a decisão de modelos inteiros ficar.
- Mapa de rugosidade dos planetas/luas (hoje só cor e normal); usar o modelo de asteroide de `Prefabs/Asteroids`.
- Usar `Outposts/Science_Outpost_01` no jogo (o construtor de prefab já suporta `Landing_Area_P`).

## Apresentação — pendências da revisão de 2026-11-10
- Fonte própria para a interface (hoje é a padrão do Unity); precisa de um arquivo de fonte com licença livre.
- Material das estações geradas por código (casco cinza liso): shader triplanar com painéis.
- Telas do cockpit: reduzir texto e aproveitar o espaço (pedido do autor em 2026-11-02).
- Oclusão de ambiente (SSAO) no renderer do URP.
- Sons: os efeitos atuais são sintetizados; trocar por gravações/biblioteca quando houver. Música.
- Migrar os textos de `LocExtra` para o `LocalizationSeed` na próxima vez que as tabelas forem regeradas.
- Câmera de docagem dentro de hangares fechados do kit: conferir se o enquadramento não atravessa paredes.
