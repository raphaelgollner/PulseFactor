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

## Próximas etapas combinadas (2026-11-24, depois da fase 5)
- Contratos de caça a piratas e Permissão de Abates da Federação. **Fase 5, etapa 4.**
- Módulos em 3 tiers e skills (recarga de escudo, sobrecarga de armas/motor). **Próxima: etapa 5.**
- Sinais no radar: nave abandonada com carga, pedido de socorro (pode ser emboscada), destroços para sucata.
- Escolta de comboios NPC entre estações.
- Estações piratas e a Smoosh (risco de multa se uma patrulha escanear a carga).
- Economia viva: NPCs comprando e vendendo de verdade; comboios atacados mexem nos preços.
- Eventos de setor (no máximo 1 por setor ao mesmo tempo, em lugares menos movimentados):
  - Vento solar perto do sol em Venera: minimapa com falha de CRT e posições embaralhadas, marcadores do HUD somem e voltam, aviso de zona de perigo no lugar do minimapa a cada 10 s; após 60 s na zona, dano no escudo e depois no casco.
  - Zonas de detritos temporárias no meio dos asteroides.
  - Invasão pirata: mensagem no lugar do minimapa + contrato temporário de apoio (pago por pirata destruído); se terminar com o apoio do jogador, recompensa da corporação atacada, resgatada na estação dela, e reputação.
  - Missão humanitária: estação danificada fica só com contratos de pedido de recursos (água, materiais de construção…), pequenos e grandes; dura no máximo 1 h.

## Notas de playtest para a próxima rodada de ajustes
- Terminal, aba Serviços: o campo do nome da nave (caixa branca) destoa do tema CRT; usar fundo escuro, texto e borda de fósforo, como o botão "Renomear". **Feito na fase 5, etapa 1.**
- Centaurus (gigante gasoso) aparece como um ponto a ~3,2 raios na foto de teste (40_planet_centaurus); provável LOD dos planetas grandes. **Resolvido (2026-11-25): não era bug do jogo; a foto de teste deixava o planeta fora do quadro.**
