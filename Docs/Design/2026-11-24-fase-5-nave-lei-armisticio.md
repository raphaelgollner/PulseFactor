# Fase 5 — Nave, lei e armistício (design, 2026-11-24)

Combinado com o autor na conversa de 2026-11-24. O que está marcado **[decisão do Claude]** foi proposta minha que o autor ainda pode corrigir; o resto é decisão dele. Substitui, onde conflitar, o GDD §3.8 (combustível) e §18.2 (multas).

## Por quê

Dar peso às escolhas do voo e do combate sem virar jogo hardcore (anti-meta do GDD §1): combustível e munição exigem atenção, mas um imprevisto nunca impede de continuar jogando (socorro e dívida). Atacar quem não é pirata passa a ter consequência (multa, reputação, revide), e as estações viram porto seguro.

## Entregas (cada uma jogável, nesta ordem)

1. **Nave** — dano por tipo de arma, munição, combustível, socorro e dívida, recarga da dobra.
2. **Lei** — revide das NPCs com escolta, multas, carga solta, travas nas estações, reputação negativa.
3. **Armistício e alertas** — zona sem armas em volta de estações e portais; o painel central vira caixa de alerta.

Os eventos de setor (vento solar, detritos, invasão pirata, missão humanitária) ficam para um design próprio depois desta fase.

## Metas, não-metas, anti-metas

- Metas: as regras acima funcionando no jogo, com aviso claro no feed e nos painéis de tudo que acontece.
- Não-metas: módulos e skills (§18.3), Permissão de Abates e caça de recompensa (§18.2), escalada de multas e status "Procurado" do GDD (ficam para depois, se ainda fizerem sentido).
- Anti-metas: ficar preso sem saída (sem combustível, sem dinheiro, com multa); punir tiro de raspão em briga com piratas; NPCs travando por falta de recurso.

---

## 1. Nave

### 1.1 Dano por tipo de arma
- Energia (Laser de Pulso, Laser Contínuo): **150% no escudo, 60% no casco**. Balística (Canhão Automático, Gatling): **60% no escudo, 150% no casco**. **[decisão do Claude: valores]**
- Vale para todas as naves (jogador, NPCs, piratas). O multiplicador é aplicado na parte do dano que cai em cada camada: o que sobra do escudo passa ao casco convertido pela proporção dos multiplicadores (ex.: tiro balístico de 30 contra 6 de escudo restante: 6 de escudo consomem 10 do tiro a 60%; os 20 restantes viram 30 no casco a 150%).
- Escudo: mantém a regra atual (`Durability`): regenera depois de alguns segundos sem levar dano, inclusive depois de zerado.
- Dano das armas: mantém os valores atuais para começar (pulso 9×4/s, contínuo 30/s, canhão 30×1,5/s, gatling 5×12/s). **[decisão do Claude]**

### 1.2 Munição
- Cada arma balística tem **1.000** tiros (`ammoCapacity` do canhão 400→1000, da gatling 2400→1000).
- Contador já existe no HUD de terceira pessoa e no painel; manter visível sempre que houver arma balística equipada.
- Recarga na estação (aba Serviços, linha Munição): mostra quanto falta e o preço (`ammoPrice` por tiro) e um botão para recarregar. **Cobra sempre, mesmo no modo de teste.** **[decisão do Claude]**
- Sem munição a arma não dispara e o feed avisa uma vez.
- **NPCs não têm limite de munição.**

### 1.3 Combustível
- Por tamanho de nave (campos novos na classe, com estes padrões):

| Tamanho | Tanque (un) | Consumo (un/km) | Alcance |
|---|---|---|---|
| P | 10.000 | 5 | 2.000 km |
| M | 18.000 | 7 | 2.571 km |
| G | 30.000 | 10 | 3.000 km |

- Gasta pela **distância percorrida em voo normal** (subluz, cruzeiro, boost). Dobra, docado e pouso/decolagem automáticos não gastam. **[decisão do Claude: pouso/decolagem não gastam]**
- Barra de combustível no painel central do cockpit, do lado oposto à fita de velocidade, no mesmo estilo. Na terceira pessoa, uma barra junto aos arcos de escudo/casco. **[decisão do Claude: terceira pessoa]**
- Avisos no feed a 25%, 10% e 0%. **[decisão do Claude]**
- Reabastecer na estação (aba Serviços): preço por unidade, cobrado sempre. **[decisão do Claude: preço inicial 0,05 cr/un — tanque P cheio 500 cr, M 900 cr, G 1.500 cr; o jogador começa com 1.000 cr; ajustar jogando]**
- O nível de combustível vai no save, por nave da frota. **[decisão do Claude]**
- **NPCs não têm limite de combustível.**

### 1.4 Tanque vazio: socorro e dívida
- Com o tanque zerado os propulsores param (acelerar, strafe e boost não respondem) e a nave freia até parar; girar continua funcionando. **[decisão do Claude]**
- Aparece o pedido de socorro: aviso no painel central (cockpit) / topo (terceira pessoa) e uma opção **Chamar socorro** (botão no painel central e item no menu do Esc). **[decisão do Claude: onde fica o botão]**
- Taxa: **300 cr + 50 cr por milhão de km** até a estação de destino. **[decisão do Claude]**
- **Com créditos suficientes:** paga e é levado à **estação mais próxima**, chegando docado (como ao carregar um save), com **25%** de combustível. **[decisão do Claude: 25%]**
- **Sem créditos suficientes:** paga o que tiver; o resto vira **dívida**, e ele é levado à **estação com estaleiro mais próxima**, docado, com 25% de combustível.
- A dívida aparece na aba **Contratos** (cockpit e terminal) com valor e estação, e só pode ser paga **naquela estação**.
- Enquanto a dívida estiver aberta, aquela estação só permite **pagar a dívida** e **pegar/entregar contratos** (mesma trava da multa, §2.4). Os 25% de combustível existem para o jogador poder sair e fazer contratos.
- A dívida não some com a morte do jogador. **[decisão do Claude]**

### 1.5 Recarga da dobra
- A dobra não gasta combustível. Ao sair dela, fica em recarga: **10 s + 80 s × (distância percorrida ÷ 1.000.000 km)**, no máximo **90 s**. **[decisão do Claude: fórmula; ajustar à maior viagem real de um setor]**
- O indicador de dobra (painel central e HUD) mostra o tempo restante; tentar dobrar em recarga avisa no feed.
- NPCs seguem a mesma regra. **[decisão do Claude]**

---

## 2. Lei

### 2.1 Quem conta
- Naves não piratas com corporação (`NpcShip.Corp`) — comerciais, escoltas e patrulhas. Naves sem corporação revidam, mas não geram multa nem perda de reputação. **[decisão do Claude]**

### 2.2 Revide
- Cada nave guarda quanto dano levou **do jogador** (escudo + casco). O contador zera após **2 minutos** sem ser atingida pelo jogador.
- **Até 25%** da vida total dela (escudo máximo + casco máximo): ignora e segue o rumo (hoje revida no primeiro tiro; muda).
- **Passou de 25%:** revida contra o jogador; se tiver escolta (ou for escolta), o grupo todo ataca o jogador.
- Atacar com raspão durante briga com piratas, portanto, não gera nada.

### 2.3 Multas e reputação
- Ao passar de 25%: multa de **500 cr** e **−3** de reputação com a corporação da nave. Uma vez por nave a cada incidente (o contador zerando abre outro). **[decisão do Claude: valores]**
- Ao destruir: mais **2.000 cr** e **−10**. **[decisão do Claude: valores]**
- Multas da mesma corporação se somam numa só.
- Feed (vermelho, como no GDD §18.4): "Multa aplicada: X cr · Pagar em: <estação>". A aba **Reputação** do cockpit mostra, por corporação, a multa em aberto e onde pagar.
- "Pagar em" mostra a estação da corporação mais próxima no momento da multa, mas **qualquer estação daquela corporação aceita o pagamento**. **[decisão do Claude]**
- **Morte do jogador zera as multas** (de todas as corporações); a reputação perdida continua.

### 2.4 Trava da estação (multa ou dívida)
- Com multa aberta da corporação dona (ou dívida naquela estação): o terminal só deixa **pagar** e **pegar/entregar contratos**. Mercado, estaleiro, armazenamento e serviços (combustível, reparo, munição) ficam travados com a mensagem do motivo.
- O pagamento fica no topo do terminal (faixa com o valor e o botão **Pagar**), visível em qualquer aba. **[decisão do Claude]**

### 2.5 Reputação abaixo de 0
- Nas estações daquela corporação: não compra naves nem recursos; vender continua permitido; serviços continuam. Contratos só os **pequenos** (menor recompensa), para subir de novo. **[decisão do Claude: venda e serviços continuam]**

### 2.6 Carga solta
- Nave de carga destruída solta contêineres com **20% da carga total** que levava (produtos do tipo que ela transporta), recolhidos como o saque dos piratas. **[decisão do Claude: as NPCs não têm porão real; usar 20% da capacidade da classe com produtos comerciais]**

### 2.7 Piratas e patrulhas
- Mantém o que já existe (GDD §18.1): piratas com armas, escudo e casco, atacam, fogem com casco baixo e soltam contêineres; patrulhas e piratas se atacam ao se cruzarem. Confirmar no jogo que as patrulhas buscam piratas ativamente dentro do alcance.

---

## 3. Armistício e alertas

### 3.1 Zona de armistício
- Dentro do bloqueio de massa de **estações e portais** (não de planetas, luas e sol), nenhuma arma dispara — de nenhuma nave, inclusive piratas e patrulhas —, mesmo com os encaixes liberados. **[decisão do Claude: só estações e portais; vale para todos]**
- O laser de mineração continua funcionando. **[decisão do Claude]**
- Feed ao entrar ("Zona de armistício: armas desativadas") e ao sair ("Armas disponíveis").
- Tentar atirar dentro da zona: aviso laranja no feed (como o de arma travada).

### 3.2 Caixa de alerta no painel central
- O radar do painel central dá lugar a uma caixa de texto com a mensagem crítica; volta quando o alerta acaba. Na terceira pessoa, o mesmo texto vai para o topo, nas notificações.
- Usos nesta fase: armistício (enquanto estiver na zona), escudo 75/50/25%/sem escudo, casco 75/50/25/5%, combustível 25/10/0%, pedido de socorro.
- Alertas passageiros ficam ~4 s; o de armistício fica enquanto durar, mas cede a vez a um alerta de dano e volta depois. **[decisão do Claude: tempos e prioridade]**
- A mesma caixa servirá aos eventos de setor (aviso de zona de perigo a cada 10 s, invasão pirata).

---

## O que fica com o construtor
- Onde guardar dívida e multas (provavelmente junto da reputação, no save), e os textos novos em `LocExtra`.
- Como a IA (`CombatBrain`) passa a ignorar o jogador abaixo dos 25% e como a escolta recebe o alvo do líder.
- Medir a maior viagem de dobra de um setor para calibrar a recarga.
- Testes EditMode para as regras puras (dano por tipo, consumo, taxa de socorro, dívida parcial, contador de 25% com expiração, multas somadas e zeradas na morte, travas) e PlayMode para o fluxo de socorro e o armistício.

---

## 4. Caça a piratas e permissão de abate (aprovado em 2026-11-25)

### 4.1 Permissão de abate
- Só a Federação concede; liberada sozinha com reputação **5** com a Federação (GDD §18.2).
- Com a permissão, cada pirata destruído pelo jogador paga **300 cr** na hora (feed) e a cada **3** piratas **+1** de reputação com a Federação. Sem ela, piratas só soltam contêineres.
- A aba Reputação do cockpit mostra se o jogador tem a permissão.

### 4.2 Contratos de caça
- Nos murais das estações da Federação e das estações de setores com campo de asteroides com piratas.
- Alvo: grupo de **3 a 5** piratas num campo do mesmo setor (aparecem quando o jogador está no setor; o campo vem no texto do contrato).
- Recompensa **1.500 cr + 500 cr por pirata**, prazo **30 min**, **+3** de reputação com quem ofereceu. Cumprido ao destruir o grupo (sem voltar à estação); paga na hora; não ocupa o porão.
- Falha (prazo): **−2** de reputação, sem multa. Pirata do grupo morto por outra nave conta. Entra no limite de contratos ativos.

### 4.3 Atalhos (F9)
- Dar/tirar a permissão (reputação da Federação em 5/4), gerar e aceitar um contrato de caça na estação mais próxima, concluir o contrato de caça ativo.

## 4.5 Identidade dos setores (pedido do autor, 2026-11-25)
- **Música por setor:** o nome do arquivo diz onde ela toca ("13. Echoes from the Station - Aster"); uma faixa pode valer para vários setores ("Stellar Rift - Cinturao - Centaurus - Venera"); "- Menu" é a do menu. No jogo, toca a lista do setor atual (1–2 voltas por faixa, transição suave); ao trocar de setor, a lista muda com transição.
- **Céu por setor:** Aster mais vivo (paz, sensação de casa); Venera mais quente; Nulus mais sombrio e misterioso; Centaurus sóbrio, pouco detalhe; Glacio tons frios; Nymora verde, tóxico/radioativo.
- **Texturas:** nova textura para o planeta Aster (a atual, feita à mão, não ficou boa); luas com mais resolução, respeitando o LOD.

## Próximas etapas
- **Etapa 5:** módulos e habilidades (GDD §18.3) — precisa de muito teste para definir as melhorias; design próprio antes de começar.
