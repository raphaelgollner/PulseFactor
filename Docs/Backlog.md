# PulseFactor — Backlog

Ideias e ajustes combinados que ainda não entraram no jogo.

## Plataformas de pouso estilo Elite (pedido em 2026-10-31, não prioritário) **Feito (ALPHA 2, 2026-11-27): número pintado, holograma só na doca concedida, mensagem de doca e tela de boas-vindas já estavam no jogo.**
Referência: print de "PAD 04" do Elite Dangerous (enviado no chat).
- Faixas laranja nas laterais e cantoneiras marcando a área de pouso.
- Número **pintado** na borda da plataforma: `01`, `02`, … `07` (sem P/M/G; sem holograma do tamanho).
- Ao pedir docagem: mensagem em destaque (topo em 3ª pessoa / painel central no cockpit):
  "Solicitação de pouso recebida e permissão concedida. Por favor, dirija-se até a doca 0X."
- Número **holográfico** só sobre a doca autorizada (junto com a seta azul); as outras não mostram holograma.
- Ao pousar: tela "Bem-vindo à <nome da estação>" (~2 s) e só depois o terminal da estação.

## Outros pendentes já combinados
- Jump gates: fila/custo/visual detalhado (ver design §9.2). **Feito (ALPHA 2, 2026-11-27): pedágio por travessia (150/300/600 cr por tamanho; sem crédito vira multa da Federação). Fila e visual novo do portal ficam para a troca para o POLYGON.**
- Relação fabricantes × corporações (quem vende o quê). **Pendente: decisão do autor (lore).**
- Posição dos encaixes de arma em cada nave. **Feito: cada nave tem os seus (marcadores Hardpoint); no Ship Builder há o marcador de encaixe.**
- Lore e nomes finais das corporações. **Pendente: decisão do autor.**

## Ajustes menores da revisão final (2026-10-31)
- Erro de conteúdo dos piratas aborta o carregamento do setor (gates são criados depois dos campos). **Feito (ALPHA 2, 2026-11-27): portais são criados antes dos campos; piratas e tráfego protegidos por try/catch.**
- Segurar W enquanto a dobra aquece já pula para o nível 2. **Feito (ALPHA 2, 2026-11-27).**
- Patrulha pirata confere chegada ao waypoint com posição do quadro anterior. **Feito (ALPHA 2, 2026-11-27).**
- Alocações de memória por quadro (HUD, registros de alvos). **Feito (ALPHA 2, 2026-11-27): textos do HUD (medidores e créditos) só mudam quando o número muda.**
- Materiais, malhas e texturas não são liberados ao trocar de setor. **Feito (ALPHA 2, 2026-11-27): Resources.UnloadUnusedAssets ao descarregar o setor.**
- Texto "PT / EN" fixo no terminal. **Feito (2026-11-25): o botão saiu do terminal.**
- Passos de quantidade no terminal (10 → 1 → 11); mensagem de compra mostra créditos no modo de teste. **Feito (ALPHA 2, 2026-11-27): no modo de teste a compra mostra 0 cr; botão MÁX e VENDER TUDO.**
- Proxies de corpos celestes podem se sobrepor na ordem errada (lua dentro do planeta). **Feito (ALPHA 2, 2026-11-27): distância desenhada cresce com a real (até 94 km).**
- Mensagem de "saída de emergência" quando o alerta só cancela o aquecimento. **Feito (ALPHA 2, 2026-11-27): só aquecendo, a mensagem é "dobra cancelada".**
- Bloqueio de massa não é rechecado durante o aquecimento da dobra. **Já estava feito (WarpController cancela o aquecimento).**
- Rotação da estação usa a posição interpolada da nave. **Feito (ALPHA 2, 2026-11-27): usa a posição do Rigidbody.**
- Lacunas de teste: gerador sem cockpit/cauda/asa; caminho de autorização perdida. **Parcial: testes novos de módulos, escolta, sinais, eventos, covis piratas, economia viva.**
- Economia: naves comerciais NPC compram/vendem e mexem nos estoques das estações (hoje só o jogador mexe). **Feito (ALPHA 2, 2026-11-27): comboios da galáxia inteira a cada 5 min de jogo, cargueiros NPC docando mexem no estoque, cargueiro destruído deixa a estação de destino em falta.**
- Economia: entregas de contratos também abastecem o estoque da estação de destino. **Feito (ALPHA 2, 2026-11-27).**
- Estaleiro: transferir nave guardada para outra estação (com custo e tempo); vender nave; reembolso parcial de peça trocada. **Feito (ALPHA 2, 2026-11-27): vender nave guardada (60% + metade de módulos e skills) e reembolso de 50% da peça trocada. O transporte já existia (2026-11-25).**
- Estaleiro: naves G e customização de peças M (hoje só cor). **Pendente: precisa de modelos G (vem com o POLYGON).**
- Fase de combate: módulos (gerador, escudo, casco, motor, carga, scanner) em 3 tiers e skills, comprados/instalados só em estaleiros. **Feito (ALPHA 2, 2026-11-27): aba MÓDULOS no estaleiro (6 módulos, 3 tiers, troca devolve 50%) e skills nas teclas 1/2/3.**
- Câmera em terceira pessoa ao entrar no estaleiro (GDD §5.3) — hoje a prévia é uma imagem 3D no terminal. **Pendente: o estaleiro ocupa a tela inteira; decidir junto com a troca para o POLYGON.**
- Estações piratas em setores sem controle de corporação nem da Federação. **Feito (ALPHA 2, 2026-11-27): Glacio ficou sem controle [decisão do Claude] com o Refúgio de Kessel e o Covil Negro, montados com peças do POLYGON (sujos e tortos), com terminal com defeito.**
- Smoosh: droga ilegal, comprada e vendida a preço alto em estações piratas. **Feito (ALPHA 2, 2026-11-27): vendida barata no Refúgio e paga caro no Covil; patrulhas escaneiam a carga (1,5 km), confiscam e multam.**
- Painel central como chat da história (a abertura da Sable já usa esse espaço; o radar volta ao terminar). **Já estava feito (abertura da Sable).**
- Remover do `PrimitiveBlockFactory` os construtores das naves antigas de blocos (hoje sem uso) e os testes de troca de peças, se a decisão de modelos inteiros ficar. **Pendente: fazer junto com a troca para o POLYGON (o gerador ainda cria os dados das naves atuais).**
- Mapa de rugosidade dos planetas/luas. **Feito (2026-11-28): make_planets.py gera <id>_rough.png (oceano e gelo lisos, rocha fosca) e o shader do planeta faz o brilho do sol na parte lisa.**
- Usar `Outposts/Science_Outpost_01` no jogo (o construtor de prefab já suporta `Landing_Area_P`). **Descartado: é do kit Creepy Cat; com o POLYGON vira outra peça.**

## Apresentação — pendências da revisão de 2026-11-10
- Fonte própria para a interface (hoje é a padrão do Unity); precisa de um arquivo de fonte com licença livre. **Feito antes: Chakra Petch e Share Tech Mono.**
- Material das estações geradas por código (casco cinza liso): shader triplanar com painéis. **Feito em parte (ALPHA 2): shader PulseFactor/HullDetail nas estações POLYGON; as de blocos saem na troca para o POLYGON.**
- Telas do cockpit: reduzir texto e aproveitar o espaço (pedido do autor em 2026-11-02). **Feito antes (painéis com 3 telas e abas).**
- Oclusão de ambiente (SSAO) no renderer do URP. **Feito (2026-11-27): SSAO no PulseFactor_Renderer (raio para a escala das estações), com opção em GRÁFICOS.**
- Sons: os efeitos atuais são sintetizados; trocar por gravações/biblioteca quando houver. Música. **Pendente: precisa de arquivos de som.**
- Migrar os textos de `LocExtra` para o `LocalizationSeed`. **Feito (2026-11-28): 373 textos migrados e tabelas regeradas; o LocExtra fica vazio para textos novos (e gera "Plataforma NN").**
- Câmera de docagem dentro de hangares fechados do kit: conferir se o enquadramento não atravessa paredes. **Já tratado: a câmera de pouso encurta quando bate em parede.**

## Próximas etapas combinadas (2026-11-24, depois da fase 5)
- Contratos de caça a piratas e Permissão de Abates da Federação. **Fase 5, etapa 4.** **Feito (fase 5, etapa 4).**
- Módulos em 3 tiers e skills (recarga de escudo, sobrecarga de armas/motor). **Próxima: etapa 5.** **Feito (ALPHA 2, 2026-11-27).**
- Sinais no radar: nave abandonada com carga, pedido de socorro (pode ser emboscada), destroços para sucata. **Feito (ALPHA 2, 2026-11-27): nave abandonada, pedido de socorro (40% emboscada onde há piratas) e destroços.**
- Escolta de comboios NPC entre estações. **Feito (ALPHA 2, 2026-11-27): contrato de escolta (comboio no ponto de encontro, 2 ondas de piratas, 2,5 min).**
- Estações piratas e a Smoosh (risco de multa se uma patrulha escanear a carga). **Feito (ALPHA 2, 2026-11-27).**
- Economia viva: NPCs comprando e vendendo de verdade; comboios atacados mexem nos preços. **Feito (ALPHA 2, 2026-11-27).**
- Eventos de setor (no máximo 1 por setor ao mesmo tempo, em lugares menos movimentados): **Feito (ALPHA 2, 2026-11-27): vento solar em Venera, detritos, invasão pirata e missão humanitária.**
  - Vento solar perto do sol em Venera: minimapa com falha de CRT e posições embaralhadas, marcadores do HUD somem e voltam, aviso de zona de perigo no lugar do minimapa a cada 10 s; após 60 s na zona, dano no escudo e depois no casco.
  - Zonas de detritos temporárias no meio dos asteroides.
  - Invasão pirata: mensagem no lugar do minimapa + contrato temporário de apoio (pago por pirata destruído); se terminar com o apoio do jogador, recompensa da corporação atacada, resgatada na estação dela, e reputação.
  - Missão humanitária: estação danificada fica só com contratos de pedido de recursos (água, materiais de construção…), pequenos e grandes; dura no máximo 1 h.

## Notas de playtest para a próxima rodada de ajustes
- Terminal, aba Serviços: o campo do nome da nave (caixa branca) destoa do tema CRT; usar fundo escuro, texto e borda de fósforo, como o botão "Renomear". **Feito na fase 5, etapa 1.**
- Centaurus (gigante gasoso) aparece como um ponto a ~3,2 raios na foto de teste (40_planet_centaurus); provável LOD dos planetas grandes. **Resolvido (2026-11-25): não era bug do jogo; a foto de teste deixava o planeta fora do quadro.**
- Dobra (2026-11-27): o efeito novo (riscos do pacote VOiD1, `WarpStreaks`) aparece somado ao efeito antigo; na dobra deve ficar só o novo. E o novo está preso à câmera: ao olhar para o lado, os riscos vêm na direção da câmera mesmo com a nave apontando para outro lado. Ele deve ficar sempre à frente da nave, vindo da direção do voo. Acontece também no cockpit: olhando para o lado, o centro dos riscos fica onde a câmera aponta, não à frente da nave. **Feito (2026-11-27): na dobra a poeira some e ficam só os riscos novos, virados para onde a nave aponta (não para a câmera).**
- Apollo nova (POLYGON, 2026-11-27): as colisões ficam muito fora das peças. A nave fica presa sobre a plataforma de pouso P, perto da borda, e não sobe nem com espaço (velocidade 0, "Encaixes travados"). Conferir a casca de colisão que o `CorpStationFactory.SaveTo` gera para essas peças. **Feito (2026-11-27): as 171 peças POLYGON não têm leitura de malha e viravam caixas inteiras; agora a casca usa os triângulos, em cubos de 4 m alinhados ao piso (pouso rente a y = 0).**
- Apollo atrás da lua (2026-11-27): com a lua entre o sol e a estação, a estação e a nave parecem totalmente iluminadas. O eclipse do `SunLight` só apaga o sol quando, visto da câmera, a lua cobre o disco do sol. Os refletores da Apollo (3500) e as luzes de pouso acendem a estação mesmo na sombra. Conferir no jogo se o sol estava mesmo coberto. Se estava, baixar os refletores e/ou a luz de preenchimento na sombra. Se não estava, a sombra da lua não chega à estação. **Conferido (2026-11-27): o eclipse funciona (atrás da lua o sol vai a 0). Na posição da Apollo, o sol fica atrás da estação no início; a lua aparece escura de lado porque o sol está de lado, sem cobrir o disco. Sem mudança no código.**
- Refazer o criador de naves e o criador de estações (2026-11-27) usando somente o conteúdo do pacote POLYGON Sci-Fi Space. Nos dois, adicionar uma categoria "All" que lista TODOS os prefabs do pacote, além das categorias normais. **Feito (2026-11-27): PulseFactor > Ship Builder e Station Builder voltaram só com o POLYGON (663 prefabs no "All"), com a cabine da Pioneer, marcador de encaixe, pousos com luzes, refletor e giroflex; salvar usa o mesmo acabamento da Pioneer e da Apollo.**
- Detalhe Cassette Futurism com normal map (2026-11-27). Não pintar o normal na textura-paleta do POLYGON: as faces de várias peças apontam para o mesmo quadradinho de cor, e o detalhe sairia esticado ou repetido.
  - Fazer um shader próprio (URP) com normal de detalhe projetado em tamanho real (triplanar, em metros), com linhas de painel, parafusos, grades e frisos.
  - Mascarar pela cor da paleta: só nas cores de casco (branco gelo, cinzas), fora de vidros, telas e emissivos.
  - Opcionais: sujeira leve nos cantos, adesivos e números de série projetados.
  - O normal pode ser gerado por código ou vir pronto do autor.
  - Aplicar na Pioneer e nas estações (Apollo e as próximas feitas com POLYGON), com fotos de antes e depois das duas. **Feito (2026-11-27): shader PulseFactor/HullDetail (Lit do URP com normal projetado no espaço do objeto, máscara pela cor da paleta) e normal gerado por código; na Pioneer e na Apollo.**
- Tela título (2026-11-27): mensagens de boot subindo no lado direito, como as do loading, com efeito de computador. **Feito (2026-11-27).**
- Cockpit da Pioneer (2026-11-27): o painel vazio e os dois maiores com gráficos azuis ganham uma tela cada, no tamanho certo. O conteúdo é de terminal em âmbar, simulando atividade de computador; um deles com gráfico. **Feito (2026-11-27): gráfico do reator no console esquerdo, registro no direito e sistemas na moldura do antigo leitor de mão; faixa central alargada para 0,70 m conforme a cabine nova.**
- Pouso em primeira pessoa (2026-11-27): ao pousar, a câmera atravessa o cockpit e as barras pretas surgem de repente. Deixar a transição suave, podendo usar elementos Cassette Futurism como na tela de loading. **Feito (2026-11-27): de dentro da cabine a câmera corta por trás de um efeito de monitor (linha de fósforo, tela âmbar com o nome da câmera); na decolagem volta do mesmo jeito.**

- Cabine da Killmonger (playtest de 2026-12-01; print do autor): a visão de cockpit fica fechada. Paredes escuras em volta, um bloco escuro no meio do para-brisa e só uma fresta clara em cima (onde aparece o sol). Duas peças ciano muito brilhantes ficam coladas nas laterais do painel. Provável: o olho e a cabine padrão estão dentro do casco do nariz da nave M (peças do casco atravessando a cabine) e as peças ciano são emissivas do casco perto da câmera. Conferir o EyePoint e a cabine da Killmonger no Ship Builder, sem regenerar a nave (naves prontas são editadas no lugar). **Feito (2026-12-01): a cabine estava dentro da ponte (Cockpit_03) e do casco; a âncora da cabine subiu 2,3 m e a cabine padrão foi reaplicada só nela (para-brisa livre acima do casco).**

- Grande Asteroide de longe (playtest de 2026-12-01, print do autor): ainda aparece como esfera na distância e bem maior do que deveria. Provável: o nível leve do `ScaledProxy` (abaixo de 40 px de raio) troca o modelo por uma esfera (`LowSphere`) do tamanho do raio do corpo, e a esfera não segue a forma comprida da rocha nem a inclinação. Para a rocha, usar a própria malha também no nível leve (ou uma rocha simplificada) e conferir o tamanho na tela de longe. **Feito (2026-12-01): no nível leve o ScaledProxy usa a própria rocha (`KeepModelFar`), sem a esfera.**
- Halo do Grande Asteroide (playtest de 2026-12-01): o autor quer o halo estático. O FPS caiu bastante e a nave batia em asteroide o tempo todo sem querer. Hoje as rochas do halo viram asteroides com colisor a 1,5 km da câmera (`AsteroidScatter.Promote`), e o halo tem de 4 a 17 rochas por célula de 4 km. Rever: menos rochas, colisão só ao mirar com o laser (ou rochas do halo sem colisão física com a nave), e medir o custo da promoção e da névoa (raymarch em tela cheia). **Feito (2026-12-01): halo fixo de 1.500 rochas (20 a 400 m) sorteadas uma vez por setor, concentradas perto da superfície; névoa com 20 passos em vez de 36.**
- Mini pedras passando na tela perto de estação (playtest de 2026-12-01): o efeito ainda aparece dentro da influência da estação. Regra do autor: só para a nave do jogador e só FORA do bloqueio de massa. Conferir `SpaceDust.NearStation` (usa `MassSource.StationLockRadius`) e se as pedrinhas vistas são da poeira ou das rochas soltas do `AsteroidScatter`. **Feito (2026-12-01): dentro de qualquer bloqueio de massa (estação ou planeta) a poeira some de vez (renderer desligado e partículas limpas); docado também.**
- Estações piratas (pedido do autor em 2026-12-01; vale para todas as piratas, inclusive as futuras): bloqueio de massa de 3 km e zona de armistício de 3 km. Nenhuma patrulha de corporação em estação pirata; só patrulhas da facção pirata que domina a estação. **Feito (2026-12-01): bloqueio de 3 km nas estações piratas (o armistício já era 3 km); patrulhas de corporação não vão a estação pirata; cada covil tem 2 ou 3 guardas da facção dele, neutros (só revidam).**

## Pedidos do planejamento (2026-11-24) — ALPHA 2
- Tabela comercial no terminal com sub-abas do setor e SISTEMA, colunas ordenáveis e botão de rota. **Feito (ALPHA 2, 2026-11-27).**
- Colunas da aba de contratos se sobrepondo. **Feito (ALPHA 2): colunas com largura fixa e quebra de linha.**
- Seletor de quantidade também na venda; VENDER TUDO. **Feito (ALPHA 2): botão MÁX por linha e VENDER TUDO.**
- Atalhos 4 esquerda, 5 central, 6 direita (7/8 trocam a aba); docado Q/E trocam a aba do terminal; TAB minimiza o terminal (com ele minimizado, M abre o mapa e 4/5/6 as telas da nave); botão de minimizar no terminal e X de fechar nas outras janelas (mapa, menu, F9, telas da nave). **Feito (ALPHA 2).**

## Playtest do ALPHA 2 (2026-11-27) — anotado, ainda não feito
- Estações piratas não podem oferecer contrato de caça a piratas (nem escolta); o mural delas fica com contrabando e serviços sujos. **Feito (2026-11-27): sem caça/escolta nos covis; contrato de contrabando de Smoosh do Refúgio de Kessel até o Covil Negro (paga mais, multa maior).**
- Terminal da estação pirata avermelhado (além do glitch). **Feito (2026-11-27): as cores do tema viram vermelho no covil e voltam nas outras estações.**
- Tela de docagem/boas-vindas da estação pirata: começa como uma estação da Federação (logo e textos normais), dá um glitch, fica vermelha e falhando, o logo da Federação aparece deformado com defeito, os textos viram mensagens de invasão de sistema, e o nome muda para o da estação pirata. Ideia: cara de estação invadida e mal cuidada. **Feito (2026-11-27): "Posto Federal K-7" com o logo da Federação, invasão em vermelho (logo deformado e tremendo, "INTRUSÃO NO NÚCLEO", "QUEM MANDA AGORA?") e o nome do covil redigitado.**
- Uma das estações piratas voando sozinha (sem asteroide embaixo), escondida no meio de muitos asteroides em volta. Se der, neblina volumétrica avermelhada na área dela. **Feito (2026-11-27):** o Covil Negro mudou para o Cinturão Interno, voando sem rocha (tanques e motores velhos por baixo) dentro de um cerco de ~240 rochas do POLYGON (190–420 m em volta, aglomerados até 620 m), com corredor de 48° até cada plataforma e céu aberto por cima. Rochas fora da casca de colisão (colisor de cada uma). Neblina vermelha feita com cartões de névoa (URP sem volumetria) e luz vermelha no meio.
- Naves do pacote POLYGON para reaproveitar (antes de implementar, decidir nomes e tipo assault, cargo ou scout de cada uma):
  - Caças: SM_Ship_Fighter_01, _02, _03, _04, _05.
  - Caças pesados: SM_Ship_Fighter_Heavy_01, _02, _03, _04.
  - Bombardeiros: SM_Ship_Bomber_01, _02, _03, _04.
  - Furtivas: SM_Ship_Stealth_01, _02, _03, _04, _05.
  - Transporte: SM_Ship_Transport_01, SM_Ship_Massive_Transport_01.
  - Cruzadores: SM_Ship_Cruiser_01, _02, _03.
  - Grandes: SM_Ship_Galactic_Carrier_01 (e _Armor_01), SM_Ship_Colossal_01.
  - Estações prontas: SM_Ship_Station_01 a _06 (podem virar estações ou cenário).
  - **Proposta (2026-11-27, aguardando aprovação do autor):** nomes, tipo, doca e quem fabrica/vende.
    - Caças (Razzor, P): Fighter_01 Wasp (scout), _02 Hornet (assault), _03 Kite (scout), _04 Viper (assault), _05 Needle (scout).
    - Caças pesados (Atlas): Fighter_Heavy_01 Striker (assault, P; já nos anúncios), _02 Bastion (assault, P), _03 Warden (assault, M), _04 Rampart (assault, M).
    - Bombardeiros (Atlas, M): Bomber_01 Mallet, _02 Anvil, _03 Breaker, _04 Siege (assault, armas pesadas e lentos).
    - Furtivas (Nova, P): Stealth_01 Shade, _02 Wraith, _03 Specter, _04 Ghost, _05 Veil (scout, scanner longo).
    - Carga (Magna): Transport_01 Longhaul (cargo, M), Massive_Transport_01 Leviathan (cargo, G); somam às Cargox T1/T2.
    - Cruzadores (Federação, G): Cruiser_01 Sentinel, _02 Paladin, _03 Vanguard (assault; primeiro só patrulha NPC).
    - Galactic_Carrier e Colossal: só NPC/cenário (capitais).
- Novo portal de salto com as peças do POLYGON: SM_Veh_WarpGate_Outer_01 (anel fixo), SM_Veh_WarpGate_Inner_01 (anel interno girando) e SM_Veh_WarpGate_Glow_01 (brilho, girando ao contrário e pulsando). Trocar o portal atual (kit) por ele, com a casca de colisão deixando o centro livre. **Feito (2026-11-27, PolyGateFactory → Prefabs/JumpGate/PolyGate.prefab): raio de 1100 m, abertura de ~420 m, colisão só no anel de fora, borda rosa trocada por âmbar fraco, 4 telas (2 de cada lado, versão outdoor) e placa da Federação.**
- Anúncios nas estações (telas e placas): anúncios de naves, informativos da Federação e placas das corporações, na estética do jogo. Mockups feitos em Docs/Art/Ads (2026-11-27); implementar depois de aprovados. **Aprovados (2026-11-27). Feito (2026-11-27), só na Apollo e nos covis piratas:** moldura própria 16:9/9:16 (AdBoards.cs), shader CRT PulseFactor/AdScreen, troca a cada 18 s com estática (AdScreen.cs), luz de fundo na cor média do anúncio. Apollo: 3 telas de 48 m e 2 verticais com Nova, Magna (Cargox), Atlas e Federação. Covis: molduras tortas e enferrujadas, tela com defeito, anúncios da Federação vandalizados (Docs/Art/vandal_ads.py: "WHO'S THE LAW NOW???", "SMOOSH THRILLS!", "TOLL? LOL", "GOT SMOOSH?"). **Feito depois (2026-11-27):** telas no portal com a versão "outdoor" (Docs/Art/outdoor_ads.py), placa da Nova na Apollo e da Federação no portal. Nos covis, algumas telas ficam em plataformas soltas na borda (sem ligação visível com o deck). Plano original:
  - Telas: moldura do POLYGON ampliada (SM_Prop_Screen_07 ou _02 deitadas no pacote, girar em pé; para vertical, girar 90°), com a imagem do pacote escondida e um quad emissivo com o anúncio por cima; luz de fundo plana (emissivo forte e uma luz da cor média do anúncio na frente da tela).
  - Efeito CRT no shader da tela: linhas de varredura, máscara RGB, preto levantado, brilho vazando e a faixa clara rolando (como Docs/Art/Ads/screen_preview_*.png); trocar de anúncio a cada ~20 s com um corte de "sintonia".
  - Lugares: estações (paredes externas e perto dos pousos) e o novo portal POLYGON; horizontais (1600x900) e verticais (900x1600).
  - Naves sempre de frente (mesmo ângulo da Pioneer) e estações vistas de cima.
- Estilos de anúncio por corporação (2026-11-27, Docs/Art/ad_styles.py): Nova científica/exploração (azul, carta estelar, órbitas), Magna industrial/carga (chapa de aço, faixas de perigo, manifesto de carga), Atlas segurança (oliva e grafite, mira, chevrons), Federação sóbria (marinho, creme e dourado, selo, aviso oficial). Os anúncios do jogo seguem esses estilos.
- Tamanho das telas (mockup 2026-11-27): as telas do POLYGON esticadas ficam 4:3, com moldura grossa e botões gigantes, e o anúncio 16:9 não preenche. Usar moldura própria 16:9 e 9:16 (caixa escura com friso âmbar). Legibilidade com câmera de 60°: tela de 40 m lê bem o título até ~100 m; de 80 m, até ~200 m. Telas perto dos pousos com 40–60 m; no portal, 80 m ou mais. Texto pequeno não se lê de longe: versão "outdoor" com título e chamada grandes.
- Cargueiras da Magna Hauling (2026-11-27): Cargox T1 (P, 220 t, 14 000 cr) e Cargox T2 (M, 750 t, 98 000 cr), feitas pelo autor no Ship Builder. Pintura de fábrica laranja (casco) e amarela (asas, painéis, motores) por MagnaShips.Livery (rodar de novo depois de salvar a nave no builder). Vendidas só nas estações da Magna. Números para balancear em PrimitiveBlockFactory.
- Estação de teste com hangares (2026-11-27, HangarTestStation.cs → Station_hangar_test.prefab, fora dos setores): 3 hangares POLYGON (escala 1,8, porta 50 x 20 m) só M, portas que abrem com nave perto (HangarDoor), 2 plataformas P e 1 G. O jogo agora entende Landing_Area_M / Landing_Area_G (tamanho fixo) e hangar com HangarMouth: o pouso entra reto pela porta e a decolagem sai de ré. Não testado em voo: falta pôr a estação num setor para testar.
- Luz de borda rosa do POLYGON. **Feito (2026-11-28): padrão âmbar fraco (0,32; 0,2; 0,08) em todos os materiais dos dois pacotes POLYGON (PolygonMaterials.cs, menu "POLYGON Materials Standard"; rodar de novo se reimportar um pacote).**

## Overhaul de armas e encaixes (pedido em 2026-11-27) — **feito em 2026-11-28, menos o Canhão de Íons**
- Armas novas com os modelos do POLYGON (o autor está renomeando os prefabs na pasta Hardpoints; não mexer antes de ele avisar):
  - **Laser de Plasma** (energia): atributos do laser de pulso atual (9 de dano, 4 tiros/s, 1500 m, 3 de energia por tiro, 1100 m/s).
  - **Metralhadora** (balística): atributos do autocanhão atual (30 de dano, 1,5 tiro/s, 1800 m, 1000 balas, 900 m/s).
  - **Canhão de Íons** (energia): **fica para depois (2026-11-27): não entra no jogo nesta etapa, nem na lista do Estaleiro.** Tiro pesado e lento. Proposta para o autor ajustar: 40 de dano, 0,8 tiro/s, 1600 m, 700 m/s, 10 de energia por tiro, 3000 cr.
  - **Saem do jogo:** Gatling e Laser contínuo (decidido em 2026-11-27). No save, quem tiver uma delas recebe a equivalente: Gatling vira Metralhadora; Laser contínuo vira Laser de Plasma (o Canhão de Íons ficou para depois).
  - Lança-foguetes: tem prefab no pacote, fica de fora por enquanto.
- Encaixes por tamanho: naves P só têm encaixe P; naves M e G podem ter encaixes P e M.
- Tiers: toda arma tem MKI, MKII e MKIII, em P e em M (ex.: Laser de Plasma P MKI ... M MKIII). Os prefabs da pasta Hardpoints já seguem esses nomes.
  - Cada tier soma 5% nos atributos; a M já começa 5% acima da P e sobe 5% por tier também.
  - **Somado, não composto** (decidido em 2026-11-27), sobre a P MKI (= valores base acima): P MKI +0%, P MKII +5%, P MKIII +10%; M MKI +5%, M MKII +10%, M MKIII +15%.
  - Sobem juntos: dano, cadência, alcance, velocidade do projétil, gasto de energia por tiro e preço.
  - Exemplo, Laser de Plasma M MKIII: 10,35 de dano, 4,6 tiros/s, 1725 m, 1265 m/s, 3,45 de energia por tiro, 1725 cr.
- Hardpoint_Indicator: prefab que vai em todas as naves, marcando onde a arma aparece (encaixe vazio visível). **O autor põe os encaixes à mão em cada nave, inclusive nas que já existem**; o código só lê o que ele marcou.
- Regra a partir de 2026-11-27: não criar nem alterar nada que não seja do pacote POLYGON.
- Laser de mineração: prefab `Mining_Laser` na pasta Hardpoints (feito pelo autor em 2026-11-27); só P, MK-I a MK-III, comprado no Estaleiro.
- Prefabs na pasta `Assets/_Project/Prefabs/Hardpoints` (2026-11-27): Laser_Plasma e Metralhadora completos (MKI a MKIII, P e M); Canhão de Íons só MKI_P e MKII_P por enquanto (faltam MKIII_P e os três M); Hardpoint_Indicator; Mining_Laser; bases de torre SM_Prop_Turret_Base_Single/Double_07 a _09.
- **Disparo (arrumar junto com as armas novas):** o tiro sai da boca do cano de cada arma. O autor põe um objeto vazio `Muzzle` na ponta de cada cano (dois nos canos duplos; o tiro alterna entre eles); o tamanho do projétil acompanha a arma (nem minúsculo, nem maior que ela; M um pouco maior que P).
- **Efeitos do POLYGON que dá para usar:** FX_Laser_Shot (tiro com clarão e impacto), FX_Laser_Bullet (projétil em loop e impacto), FX_Electricity (bom para o Canhão de Íons e o laser de mineração), FX_Explosion (fumaça, detritos e rastro), FX_Missiles (para o lança-foguetes, depois), FX_Exhaust_Trail e FX_Ship_Trail.
- **Sons:** o pacote POLYGON não tem nenhum som; os tiros continuam com os sons atuais do jogo (ou com sons novos de outra fonte, a decidir).

## Estação nova do autor (2026-11-27) — **feito em 2026-11-28: Posto Científico Bravo em Glacio (2 pousos P e 1 M, 12 luzes nas lâmpadas, casca de 183 caixas)**
- Feita pelo autor no Station Builder: `Prefabs/Stations/Built/Station_atlas_-_science_outpost_bravo.prefab` (fonte em `Built/Source/`). É da Atlas (posto científico).
- Tirar as colisões internas e inúteis, pôr luz pontual onde houver asset de lâmpada e ajustar o que faltar para funcionar no jogo (pousos, casca de colisão, luzes).
- Colocar em algum lugar de Glacio.

## Anúncios como assets (2026-11-27) — **feito em 2026-11-28: 10 painéis em PolygonSciFiSpace/PulseFactor/AdPanels, categoria "Anúncios" do Station Builder**
- Os anúncios completos viram prefabs próprios e aparecem no Station Builder para colocar à mão.
- Só o painel, sem suporte nem extras: um horizontal (16:9) e um vertical (9:16) por grupo.
- Grupos: Nova, Magna, Atlas, Federação e Piratas (vandalizados, com a tela falhando).
- Cada prefab tem tudo o que as telas atuais têm: shader CRT, troca entre os anúncios do grupo com estática, luz de fundo na cor do anúncio e colisor.

## Tela de compra e customização de naves — overhaul (2026-11-27) — **feito em 2026-11-28**
- Abas do Estaleiro, nesta ordem: **DISPONÍVEIS PARA COMPRA** (antiga COMPRAR NAVE), **ARMAMENTOS** (antiga ARMAS), **CUSTOMIZAÇÃO** (antiga MODIFICAR NAVE ATUAL). Estética do terminal mantida (as cores do mockup do autor só separam as áreas).
- Prévia 3D em todas as abas: nave sempre centralizada; o jogador gira segurando o mouse e, ao soltar, ela volta a girar devagar sozinha.
- **DISPONÍVEIS PARA COMPRA:** prévia grande à esquerda; no meio, a lista com os nomes das naves à venda (sai a grade de miniaturas); à direita, a descrição da nave clicada (fabricante e para que serve) e, embaixo, velocidade máxima, carga, encaixes (quantidade e tamanhos) e preço.
  - A nave é sempre vendida na cor de fábrica (cada nave tem a sua). A escolha de cor sai da compra.
- **ARMAMENTOS:**
  - Prévia da nave atual com os encaixes cheios (arma) ou vazios (Hardpoint_Indicator).
  - Abaixo da prévia, um quadrado por encaixe com tamanho e número (P 01, P 02, M 01...); quantidade e tamanhos variam por nave.
  - Clicar num encaixe filtra a lista do meio para as armas compatíveis: encaixe P aceita P; encaixe M aceita P e M. A câmera dá um leve zoom no encaixe (sem colar) e a arma ganha contorno âmbar.
  - Clicar numa arma mostra à direita a descrição, o DPS, a munição ou o gasto de energia e o valor.
  - COMPRAR pede confirmação. Se o encaixe já tiver arma, ela é vendida por 50% do preço e a confirmação mostra esse valor.
  - Depois (outra etapa): o armazenamento da estação guarda armas, módulos, skills e carga, além das naves.
- **Grupos de fogo:** saem do Estaleiro; o jogador define no painel da nave. Padrão: encaixe 1 no Grupo 1 (botão esquerdo), encaixe 2 no Grupo 2 (botão direito), os demais no Grupo 1.
- **Laser de mineração:** passa a ser comprado (a Pioneer não começa mais com ele; começa com um **Laser de Plasma P MKI**). Só tamanho P, com MK-I a MK-III (+5% por tier, como as armas). Dois lasers de mineração ao mesmo tempo mineram mais rápido: as velocidades somam (dois iguais = 2x). O autor vai procurar um prefab do POLYGON para ele.
- **CUSTOMIZAÇÃO:** prévia grande com o painel de cores ao lado e o valor embaixo. Três escolhas: **Cor primária**, **Cor secundária** (as naves do POLYGON já têm mais de uma cor no asset) e **Propulsores**, só Âmbar (padrão) ou Ciano.

## Pendências do overhaul (2026-11-28)
- Cargox T2 perdeu os Hardpoint_Indicator_R/_L ao ser regravada. **Resolvido (2026-11-28): o autor recolocou os marcadores (M).**
- Mining_Laser grande demais na Pioneer. **Resolvido (2026-11-28): o autor reduziu o marcador P (escala 0,69); a arma segue o marcador.**
- Propulsores refeitos pela boca de cada motor (Nozzles.cs; fotos em Logs/Snapshots/thrusters_*.png). Os motores 06 e 07 do pacote (Cargox T2) não têm brilho no mapa de emissão: a boca é estimada em 45% da face de trás.
- Duval Light com números provisórios (caça P, 16 000 cr, Razzor): ajustar.

## Fabricantes das naves POLYGON (decidido pelo autor em 2026-11-28) — **feito em 2026-11-28**
- As naves ficam em `Prefabs/Ships` (prefabs renomeados com o fabricante na frente; manter os ids internos para não quebrar saves).
- Pioneer: P, Scout, Atlas Universal.
- Magna_Cargox_T1: P, Cargo, Magna Hauling. Magna_Cargox_T2: M, Cargo, Magna Hauling.
- Atlas_Duval_Light: P, Assault, Atlas Universal.
- Magna_Heavy_Duty_Daddy (SM_Ship_Bomber_02): P, Assault, Magna Hauling.
- Atlas vira fabricante de naves (hoje só existem Razzor, Cybertech, Master Hauling e Magna). A Nova Technology ainda não tem nave: o autor vai fazer.
- Feito junto (2026-11-28): raio do laser de mineração proporcional à arma, tiro mínimo menor (nunca maior que a arma), sons novos ligados (Dobra_Charging na carga da dobra, Cross_Portal no portal, Ship_Land ao docar, Ship_Takeoff ao decolar, Glitch_01–03 nas falhas piratas: boas-vindas invadida, terminal vermelho e telas com defeito).
- Heavy Duty Daddy (nave inteira do pacote): cabine da Pioneer no vidro do nariz, casco com PF_Hull_Ice e 2 propulsores nos motores laterais.
- Armas com a estética do jogo (2026-11-28): material PF_Weapon_Ice (casco claro com o detalhe Cassette Futurism em placas pequenas) nos prefabs da pasta Hardpoints (WeaponFinish.cs; o Hardpoint_Indicator não muda). Foto: Logs/Snapshots/weapons_finish.png.
- **Fase de testes:** todo estaleiro vende todas as naves POLYGON com encaixe (10 estações). Quem vende o quê fica para depois.

## Playtest de 2026-11-28 — **feito em 2026-11-28 (cabine da T2 conferida em foto: Logs/Snapshots/t2_cockpit.png)**
- Cargox T2: o olho do piloto (cabine da Pioneer) ficou lá atrás, dentro da estrutura de carga (olho em z = +11,95 no prefab, e a traseira é +Z). O PolyCabins usou a cúpula SM_Veh_Part_Cockpit_05, que nessa nave fica atrás. Levar a cabine para o nariz.
- Visão em terceira pessoa muito distante (visto na Cargox T2): revisar a distância da câmera pelo tamanho da nave.
- Efeitos novos de dobra (riscos) atravessam a nave na terceira pessoa; o autor ainda não sabe se gostou. Avaliar: riscos por trás da nave, ou mais afastados dela.

## Combate e piratas (playtest de 2026-11-28) — **feito em 2026-11-28; falta o autor testar em voo**
- Piratas fortes demais: o autor não consegue destruir nenhum. Rever o equilíbrio (escudo, casco e dano deles contra as armas novas).
- Piratas passam a usar as naves POLYGON de Scout e Assault que fizemos e as armas novas (Laser de Plasma e Metralhadora, com tiers).
- Metralhadora e variantes (MK-I a MK-III, P e M): aumentar a cadência (está muito lenta). Munição base: 5000 (hoje 1000).
- IA dos piratas menos precisa e com padrões de voo: voam juntos, se dispersam por alguns segundos e depois se reagrupam.
- Retorno do acerto (ver depois, junto com o combate): está difícil acertar e saber se acertou.
  - Som curto de "hit" ao acertar.
  - "Hit marker" no cursor quando o tiro acerta.
- Mira de trajetória (antecipação): um marcador mostrando onde atirar para acertar o alvo marcado, conforme a velocidade do tiro e o movimento do alvo.

### O que foi feito (2026-11-28)
- Cargox T2: ferramenta "PulseFactor/Fix Cargox T2 Cabin" leva a cabine (POV, olho, telas, terminais e luzes) para 2,5 m do bico da cúpula Cockpit_05, direto no prefab pronto (sem regravar a nave).
- Terceira pessoa: distância pelo tamanho visto de trás (largura, altura e só 45% do comprimento), não mais pela diagonal. A Cargox T2 fica a ~38 m em vez de 70 m; Pioneer e Duval ficam praticamente iguais.
- Dobra na terceira pessoa: os riscos ficam centrados na nave e saem só da borda de um círculo maior que ela (cone oco), passando em volta da nave. No cockpit, igual a antes.
- Metralhadora: 5 tiros/s (antes 1,5), 12 de dano por tiro (60 de dano/s, antes 45) e 5000 balas. Recarga ainda a 1 cr por bala (5000 cr para encher): avaliar.
- Piratas: naves POLYGON Scout/Assault com encaixe (hoje Pioneer, Duval Light e Heavy Duty Daddy), armas novas do tamanho do encaixe (MK-I 60%, MK-II 32%, MK-III 8%) com modelo e bocas de cano. Escudo 50%, casco 70%, regeneração do escudo 30% (e demora o dobro), dano 50%, mira 3x menos precisa.
- IA em grupo: ataca perto do líder (8–12 s), se espalha cada um para um lado sem atirar (3–5 s) e volta.
- Acerto: marcador em X na mira (claro no casco, ciano no escudo, vermelho e maior ao destruir) e um "tic" curto (hit_marker.wav, gerado; pode trocar).
- Mira de trajetória: o losango de antecipação já existia (pequeno); ficou maior, com miolo.
- Painéis pequenos de parede: 20 prefabs (Nova, Magna, Atlas, Federação, comida, cargueiros, minério, 3 terminais animados), categoria "Anúncios" do Station Builder. Gerador: Docs/Art/small_ads.py; prefabs: "PulseFactor/Generate Small Ad Panels".

## Ajustes do playtest (2026-11-28, tarde) — **feito em 2026-11-28** (propulsores da T2 com a boca estimada em 30% da face; "Plataforma 01" sem tamanho; Bravo da Nova)
- Cargox T2: os círculos de brilho dos propulsores ainda estão maiores que as saídas (motores Engine_06/07 sem brilho no mapa do pacote; hoje a boca é estimada em 45% da face de trás). Reduzir/medir de novo e conferir em foto.
- Corporações trocadas: Atlas é segurança privada e combate; Nova é a científica. O Posto Científico Bravo passa a ser da Nova. O autor vai salvar a estação com outro nome no Station Builder e mudar os anúncios dela; depois, apontar a estação no jogo para o prefab novo, com a corporação Nova.
- Indicadores de docagem: tirar o tamanho da plataforma. Ex.: "Plataforma 01" em vez de "Plataforma 01 (P)".

## POLYGON Sci-Fi Worlds (importado em 2026-11-28)
- Pasta `Assets/PolygonSciFiWorlds` (no .gitignore, pacote pago). Os materiais URP do pacote (`URP_Extract_Me.unitypackage`) foram extraídos; 14 materiais com shader do Amplify que não compila (terreno, céu, plantas, holograma) viraram URP Lit/Unlit pelo PolygonMaterials.
- Station Builder: ~815 peças novas, com "·W" no nome. Categorias novas: Módulos (Pod) 61, Sucata 137, Comércio 89; e mais nas existentes (Estrutura 152, Letreiros 107, Equipamentos 67, Carga 45, Luzes 13, Ambiente 61, Props 61, Naves 20, Plataformas 2). Personagens, armas de mão, plantas, chão de planeta e efeitos ficaram de fora.
- Ship Builder (2026-11-28, pedido do autor): entra tudo que serve para nave — Detalhes ~204 (greebles, antenas, luzes, props), Sucata ~130 (para naves piratas), Carga ~21 (caixas), Naves prontas ~26 (veículos), Armas 4. Ficam de fora pods, prédios, lojas, placas, terreno e plantas.
- Conferir: alguns materiais convertidos podem ter ficado pretos ou rosados (peças de terreno com triplanar); as fotos estão em Logs/Snapshots/worlds_parts.png.
- Prefabs de base de torre soltos na raiz de Assets (20, SM_Prop_Turret_Base_Single/Double_01 a _010). **Movidos (2026-11-28) para `Prefabs/Hardpoints/Bases`**: 6 tinham o mesmo nome de versões já editadas em Hardpoints, e ficaram separados para não sobrescrever.

## Playtest (2026-11-28, noite) — **feito em 2026-11-28**. Os itens:
- **Portal:** as três peças ficam no pivô do pacote e só o Inner e o Glow giram. A saída do portal tem altura sorteada dentro da abertura.
- **Cabines:** todas as naves do Built e a Pioneer usam o Frame_03.
- **Estação "sambando":** fica com o autor. Os giratórios dos anúncios estão centrados e o StationSpin só existe nas estações antigas em anel.
- **Encaixes travados no alvo:** ao marcar um destino (portal, estação, campo), aparece "ENCAIXES TRAVADOS [G]" junto do marcador do alvo. Esse aviso deve aparecer só ao marcar naves. Mesmo assim, não deve ficar no marcador do alvo, só em cima, no HUD.
- **Estação "sambando" e efeito do portal girando torto:** o autor vai conferir os prefabs e tentar corrigir as posições na mão. Teste dele: SM_Veh_WarpGate_Outer_01 como objeto pai e SM_Veh_WarpGate_Inner_01 como filho não ficam desalinhados. A explicação dele ficou incompleta e precisa ser retomada antes de mexer no PolyGateFactory. No print, o brilho ciano e o disco do centro ainda aparecem fora do centro do anel.
- **Painel central:**
  - tirar o aviso de bloqueio de massa (ele já aparece no painel direito, linha "Dobra"); fica só o de armistício;
  - linha 1: "ZONA DE ARMISTÍCIO";
  - linha 2: "Encaixes travados".
- **Efeito de dobra:**
  - remover o efeito de dobra que o autor adicionou ao projeto e voltar ao que existia antes (WarpStreaks);
  - acrescentar algumas linhas coloridas (verde, vermelho e azul), em menor quantidade, somadas às brancas.
- **Terceira pessoa:**
  - depois de morrer em combate com piratas e pagar o seguro, a câmera ficou mais distante da nave (provável: a distância não é recalculada ao trocar a nave, conferir o CameraRig.Attach);
  - aproximar mais a nave na terceira pessoa.
- **Cabine 3:** a peça cinza que tampa o centro da visão na cabine em primeira pessoa é a cabine 3 do pacote (SM_Veh_POV_Cockpit_*). Testar com os modelos 2 e 1.
- **Piratas nos campos de asteroides:**
  - hoje aparece um enxame de 5 a 8 piratas logo que o jogador chega, e assim é impossível minerar;
  - tirar a regra dos grupos e fazer aparecer sempre 1 pirata por vez;
  - com o jogador dentro da zona do campo, a cada 10 minutos sortear uma chance de 5% de aparecer mais 1 pirata;
  - ele surge a no mínimo 5 km e no máximo 10 km do jogador.

## Pinturas Exclusivas (pedido do autor em 2026-11-30) — anotado, ainda não feito
Prévia aprovada: `Logs/Snapshots/liveries_atlas.png` e `liveries_close.png` (shader da prévia guardado fora do projeto; padrão gerado no shader, só nas chapas do casco; na versão final manter rebites e linhas de painel por cima).
- **Primeiro lote: 6 pinturas militares da Atlas Universal:** Digital Floresta, Digital Deserto, Selva, Urbano Estilhaçado, Tigre e Faixas Táticas.
- **Só para naves da corporação dona** (as da Atlas só em naves fabricadas pela Atlas) e **vendidas/aplicadas só em estações com estaleiro dessa corporação**.
- **Liberadas no futuro** por reputação com a corporação ou por missões de história.
- Ao liberar a primeira, aparece a seção **"Pinturas Exclusivas"** na personalização, **abaixo das pinturas padrão**.
- A exclusiva **substitui** a pintura padrão: sem mistura, **uma ativa por vez**.
- Depois de liberada, **aplicar é gratuito**, sempre respeitando as duas regras acima.
- **Sugestão de liberação [sugestão do Claude, aguarda o autor]** (faixas de reputação que já existem: 10 / 25 / 50 / 80):
  - Faixas Táticas: reputação 10 com a Atlas (a primeira, para mostrar a seção cedo).
  - Digital Floresta: reputação 25.
  - Digital Deserto: reputação 50.
  - Urbano Estilhaçado: reputação 80.
  - Selva: missão de história com a Atlas contra os Marauders.
  - Tigre: missão de história final da Atlas no Capítulo 1, contra o "Wolf" (o tigre caça o lobo).

## Limpeza e preparação (pedido do autor em 2026-12-01)
- **Anúncios da Nova:** **feito.** A Nova virou Nova Biotechnology (biotecnologia e exploração): outdoor e vertical novos (Nymora, hélice de DNA), Nova Medical, placa e anúncio pequeno com o nome novo (`Docs/Art/nova_bio_ads.py`). Nenhum anúncio da Nova mostra mais a Pioneer, que é da Atlas.
- **Cargox Mule editável:** **feito.** Fonte em `Prefabs/Ships/Built/Source/Magna_Cargox_Mule.prefab` (`ShipSourceFromBuilt`), conferida ida e volta. Salvar no Ship Builder agora já aplica a cabine padrão e a pintura de fábrica da Magna.
- **Limpeza:** **feito.** Saíram 1.109 arquivos sem uso, com backup em `E:\PulseFactor_backup_20261201`. Os prefabs das estações de kit, Apollo, covis e estação federal antiga saíram, junto com suas malhas e materiais. Também saíram o portal do kit, o pacote VOiD1, a cena de exemplo e os dados das estações antigas. No código, saíram os geradores do pré-alpha (estações de kit e de corporação, Apollo, covis, estação de hangares, mockup de telas, PolyCabins) e as naves de primitivas. Os postos feitos pelo autor (Bravo, Entreposto Federal de Carga) ficaram.
  - **Segunda etapa (aprovada pelo autor, 2026-12-01): feito.**
    - **Tráfego e patrulhas:** o tráfego de carga usa as Cargox T1 e Mule (P) e a T2 (M). As patrulhas usam as Assault P do POLYGON.
    - **Asteroides:** os campos usam a rocha `SM_Env_Astroid_01` do POLYGON.
    - **Naves antigas:** as 17 do pré-alpha e os fabricantes Razzor, Cybertech e Master Hauling saíram.
    - **Pacotes:** Creepy Cat e HiRez foram movidos para `E:\PulseFactor_backup_20261201b`.
    - **Importador do SpaceshipMaker:** também saiu (criava blocos para os fabricantes antigos), junto com os testes e os exemplos.
  - **Conferir em voo:** as rochas soltas do Cinturão (desenhadas por instancing) não aparecem na foto de teste, mas o jogo calcula 449 delas.
  - **Planeta e lua:** `earthlike01.obj` e `moon1.obj` continuam, por serem os modelos dos corpos celestes.
- **Materiais do POLYGON Sci-Fi Worlds:** **validado.** 107 materiais e 996 prefabs, sem shader quebrado nem material nulo (`Logs/Snapshots/worlds_mats.png`). Só a planta animada (`Plants_Animated_01`, shader da Synty) fica rosa, e plantas ficam fora dos builders.
- **Naves prontas do POLYGON (Fighter, Bomber, Stealth, Transport, Cruiser...):** **descartado.** São um bloco único, com o mesmo problema da Heavy Duty Daddy antiga. A proposta de nomes de 2026-11-27 fica sem efeito.
- **Naves G:** **feito.** Ship Builder com o guia G, um pouso G de 140 m [decisão do Claude], aviso de "grande demais" e relatório de salvar dizendo em que pouso a nave cabe. O Station Builder ganhou a peça "Pouso G (140 m)" (`Landing_Area_G`).

## Mineração, sucata e refinarias (ideias do autor em 2026-12-01) — anotado, ainda não feito
- **Destroços nos campos de asteroides:** aparecem aleatoriamente, em aglomerados bem próximos, usando as peças de sucata do POLYGON Sci-Fi Worlds.
- **Scraping Laser:** mesmos modelos do laser de mineração, mas coleta sucata.
- **Refinarias (novo tipo de estação):** compram minério bruto e sucata e vendem minério processado. Não compram processados.
  - O jogador escolhe vender o bruto ou a sucata direto, ou processar, pagando uma taxa de 2% sobre o valor total dos produtos processados.
  - Minério e sucata processados valem 20% a mais por unidade.
- **Estações com estaleiro:** compram mais minérios processados.
- **Estações piratas:** a sucata vale muito para elas.
- **Recursos dos asteroides mineráveis** (somente estes):

  | Recurso | Raridade | Quantidade por asteroide |
  |---|---|---|
  | Ferro | Comum | ~30 t |
  | Gelo | Comum | ~15 t |
  | Titânio | Comum | ~10 t |
  | Cobre | Comum | ~30 t |
  | Platina | Incomum | ~5 t |
  | Ouro | Raro | ~10 t |
  | Cobalto | Raro | ~5 t |
  | Liborium | Super raro | ~3 t |

  - **Liborium:** minério super raro usado em pesquisas científicas. A Atlas paga alto por ele. Não é refinável.
- **Na nave:** todo minério fica armazenado como "Minério (Bruto)" ou "Minério (Refinado)". Asteroides só liberam o bruto.
- **Asteroide marcado dentro do alcance do sensor:** o painel do meio mostra o recurso e a quantidade restante.
- **Painel do meio:** vira o marcador de alvo quando algo é marcado, substituindo só o minimapa. Os marcadores laterais (velocidade etc.) continuam.
- **Decisões do autor (2026-12-01):**
  - **Carvão:** sai do jogo.
  - **Gelo:** não é refinável e é comprado por todas as estações.
  - **Preferências de compra por corporação e por tipo de estação:** o autor define depois.
- **Preços base redefinidos pelo autor (2026-12-01):** **feito para os recursos que já existem.**
  - Minérios: Ferro 50, Gelo 30, Cobre 30, Titânio 90, Cobalto 95.
  - Produtos: Sucata 15, Água Purificada 50, Ração Militar 35, Combustível Sólido 80, Materiais de Construção (sucata refinada) 95, Suprimentos Médicos 55, Células de Energia 75, Ligas Metálicas 95, Peças de Naves 140, Processadores 120.
  - Ilegais: Smoosh 750, **Mush Water** 350 (novo: água com alucinógenos), **Gregs** 530 (novo: alucinógeno muito forte). Os três ficam no Refúgio de Kessel, por enquanto **sem estoque** e sem produção, até existirem outros pontos de compra e venda. A multa de contrabando vale para qualquer carga ilegal.
  - Minérios novos, que entram com a mineração nova: Ouro 120, Platina 180, Liborium 620.
  - **Feito (2026-12-01):** Ouro, Platina e Liborium no jogo, com a quantidade por asteroide da tabela (±30%); o carvão saiu. Pesos nos campos e quem compra os minérios novos são provisórios (Liborium: Atlas a 1,5x; Ouro: Federação e Stellan; Platina: Helix, Stellan e Aksel); o gelo passou a ser comprado em todas as estações. A aparência da rocha entrega o minério (shader AsteroidRock); rochas sem recurso e de enfeite usam a rocha padrão.
- **O preço base é o ponto de partida.** A demanda da estação muda o preço final, e isso já está no jogo: a estação vende a 0,85 a 1,35x e compra a 0,6 a 1,4x, conforme o estoque (cheio = barato, vazio = caro), e depois aplica o multiplicador do mercado dela.
- **Processamento na refinaria:**
  - Taxa base de 300 cr, mais 2 a 8% do valor total dos recursos brutos usados, conforme a raridade.
  - O processado vale de 20 a 40% a mais que o bruto, conforme a raridade.
  - Isso substitui a regra anterior (2% fixo e +20%).
