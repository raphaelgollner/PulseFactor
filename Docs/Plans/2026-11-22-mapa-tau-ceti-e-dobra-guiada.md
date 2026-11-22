# Mapa de Tau Ceti, escala do sistema e dobra guiada — anotações (2026-11-22)

> **Implementado em 2026-11-22** (tudo abaixo, seções 1 a 7). Onde ficou no código:
> - Sistema e escala: `Scripts/Editor/SliceContentFactory.cs` (`BuildGalaxy`), nomes em `LocalizationSeed.cs`; posição de cada setor no mapa em `SectorDef.mapOrbit/mapAngleDeg`.
> - Mapa: `Scripts/Runtime/Map/SystemMapView.cs` e `MapRegions.cs` (regiões orgânicas).
> - Dobra guiada: `Warp/WarpController.cs`, `WarpDrive.cs` (alinhar/carregar/viajar), `GuidedPath.cs` (desvio de planetas); barras no `ScreenHud`.
> - Painéis: `UI/CockpitPanels.cs` (teclas 4/5, 6/7 abas, R alcance do radar); câmera vira para a tela em `CameraRig.PanelFocus`.
> - Cabines novas: marcadores `Painel_Central`, `Painel_Esquerdo`, `Painel_Direito` (cada um com filho `Screen`) já são lidos pelo `ShipModelSetup`.
> - Decisões do Claude no caminho: a dobra guiada termina a 3 km de estações e portais (o pedido de pouso é a 2 km); a viagem leva ~30 s qualquer que seja a distância (velocidade de cruzeiro = distância / 20 s); a dobra manual ficou 2x mais rápida (1.000 / 3.000 / 10.000 km/s) por causa do sistema maior.

Pedidos do autor, combinados em conversa, para implementar de uma vez quando ele mandar.
Mockup aprovado do mapa: o que foi mostrado no chat em 2026-11-22.

## 1. Sistema Tau Ceti
- Tau Ceti é só a estrela, no centro (não é setor).
- Sete setores, cada um com o nome do seu corpo principal:

| Setor | Corpo | Luas |
|---|---|---|
| Venera | planeta mais próximo | Calico |
| Nymora | planeta | Kaelos (maior), Lira (menor) |
| Aster | habitável, com anel | Luna |
| Cinturão Interno | campo denso; Grande Asteroide como referência | — |
| Centaurus | gigante gasoso, sem anel | Kiron, Folo, Nesso, Éurito |
| Glacio | frio, sem vida | — |
| Nulus | o mais distante e menor | Sulun |

- Cinturão Externo: anel de asteroides em volta de todo o sistema (borda do mapa, não é setor).
- Renomeia: Aster I → Luna, Venera I → Calico, Centaurus I–IV → Kiron, Folo, Nesso, Éurito; Cinturão → Cinturão Interno; Doca Centaurus II → Doca Folo.
- Portais (vizinhança do mapa): Venera–Nymora, Venera–Cinturão Interno, Venera–Centaurus, Nymora–Aster, Nymora–Glacio, Aster–Cinturão Interno, Aster–Nulus, Cinturão Interno–Centaurus, Cinturão Interno–Nulus, Centaurus–Glacio.
- Estações:
  - Venera: Magna, Refinaria Ignis, Posto Bastião.
  - Nymora: Instituto Helix, Laboratório Kepler.
  - Aster: Gollner, Federal de Aster, Apollo e Halden (em Luna).
  - Cinturão Interno: Central do Cinturão, Desmonte Atlas-7, Entreposto Meridiano.
  - Centaurus: Anel Ptolemy, Doca Folo, Instituto Orion.
  - Glacio: Observatório Vega.
  - Nulus: Base Sentinela.

## 2. Mapa (M)
- Mapa único do sistema, centralizado na estrela; setores com borda orgânica (não poligonal), que não envolvem só o próprio planeta.
- Zoom para dentro de um setor: planeta, luas em órbita, estações, campos e portais (com o setor de destino).
- Marcador do jogador sempre visível, em qualquer zoom.
- Painel esquerdo: busca (planetas, luas, estações, campos) com "Traçar rota" e "Ver no mapa".
- Painel direito: contratos ativos, cada um com "Traçar rota" quando fizer sentido.
- Rota desenhada passando pelos portais.

## 3. Nomes só ao passar por cima
- Mapa e marcadores em voo mostram só ícones. O nome aparece com o cursor em cima (mapa) ou com a mira perto do ícone (voo) e some ao sair.
- Alvo marcado e destino da rota mostram o nome sempre.

## 4. Alturas
- Estações ganham elevação acima ou abaixo do plano equatorial do planeta de referência (campo `elevationDeg` já existe).
- No zoom do setor: traço vertical do ícone até o plano do planeta e ▲/▼ (estilo mapa do Elite).

## 5. Escala
- Planetas enormes; Centaurus gigante de verdade. Raios aprovados:
  - Venera, Nymora, Aster: 10–14 mil km.
  - Centaurus: 90–120 mil km.
  - Glacio: ~8 mil km. Nulus: ~4 mil km.
  - Luas: 2–5 mil km.
- Estações mais perto da superfície em proporção; distâncias do sistema e dos setores crescem bastante.
- Velocidade da dobra ajustada para manter as viagens curtas. [decisão do Claude, sem número fechado pelo autor] Alvo: 20–40 s entre estações do mesmo setor, 1–2 min até um portal.

## 6. Dobra guiada (como o Quantum Travel do Star Citizen)
- Ligada por padrão; pode ser desligada no painel da nave (desligada = dobra manual de hoje, com níveis W/S).
- Precisa de um alvo marcado; o alvo fica travado durante a viagem.
- Só dentro do setor: se o destino estiver em outro setor, a dobra vai até o portal do caminho e termina ali. Depois de atravessar o portal, o jogador aciona de novo.
- Sequência:
  1. Alinhar: o jogador mira no alvo; barra de alinhamento enche em 5 s.
  2. Aquecer: barra de carga da dobra enche em 10 s.
  3. Viagem: a nave acelera e desacelera sozinha e sai da dobra a uma distância segura do alvo (fora do bloqueio de massa).
  - Cada barra enche separada, no HUD. [decisão do Claude] Se a mira sair do cone de alinhamento, a barra de alinhamento esvazia.
- Durante a dobra guiada o jogador só move a câmera (primeira e terceira pessoa); não controla a nave.
- Cancelar: segurar J. O HUD mostra "Dobra cancelada".

## 7. Painéis da cabine (proposta do Claude, aguardando o autor)
Pedido: três painéis úteis e fáceis de ler, como os do Elite. Referências do autor: central = minimapa com "Sistema - Setor" no topo; direito = barras de casco/escudo.

### Painel central (sempre visível)
- Topo: "Tau Ceti — Venera", centralizado e ajustado ao tamanho.
- Radar 3D em elipse (estilo Elite), com o mesmo traço de altura das estações no mapa: o ícone fica acima/abaixo do plano da nave e tem um traço vertical até ele.
- Alcance com 3 níveis (proposta: 2 km, 10 km, 50 km), trocados por tecla; na dobra passa sozinho para a escala do setor.
- Cores: hostil vermelho, neutro branco, aliado verde, alvo marcado laranja com destaque, estações ciano com ícone próprio, saque roxo, asteroides apagados.
- Fora do alcance: planeta, luas, estações e portais aparecem como seta na borda da elipse.
- Rodapé curto: alvo marcado e distância.

### Painel esquerdo — Externo (oculto até abrir)
- Abas: Feed (padrão), Contatos, Contratos, Reputação.
- Contatos: naves e estações por perto, com distância. Clicar marca como alvo, o que alimenta a dobra guiada. Ali também ficam "Pedir pouso" e "Chamar".

### Painel direito — Interno (oculto até abrir)
- Abas: Status (padrão), Armamento, Inventário, Sistemas.
- Status: casco, escudo, energia, carga ocupada, estado da dobra.
- Armamento: armas, munição e grupos 1/2/3.
- Inventário: carga.
- Sistemas: módulos e liga/desliga da dobra guiada (o "painel da nave" da seção 6), luzes e assistências de voo.

### Topo do mapa (M)
- Hora atual, créditos, nave, localização e combustível.

### Abrir e fechar
- 4 abre o esquerdo e 5 abre o direito (proposta). Apertar de novo troca a aba; Esc ou segurar a tecla fecha. Também dá para clicar nas abas.
- Na cabine, a câmera gira suave até o painel (cerca de 35° para o lado e um pouco para baixo), dá um leve zoom e trava a câmera livre. O mouse vira cursor do painel; a nave segue o curso e o teclado continua pilotando.
- Na terceira pessoa não há cabine: o mesmo painel desliza da borda da tela como holograma do HUD, e o radar central vai para a parte de baixo do HUD.

### Requisitos para o design das cabines
- Três telas, cada uma com marcador próprio no prefab: `Painel_Central`, `Painel_Esquerdo` e `Painel_Direito`, cada um com filho `Screen`.
- Proporção fixa:
  - Central: 16:9.
  - Laterais: 2:1, como as referências.
- A tela renderiza uma RenderTexture de 1024×576 ou 1024×512, com fonte grande e no máximo cerca de 8 linhas por página, para acabar com o texto minúsculo.
- Cada `Screen` fica de frente para o `EyePoint`, isto é, perpendicular à linha do olho, e na vertical.
- Posições a partir do `EyePoint`:
  - Central: logo abaixo do nariz, 20–25° abaixo da linha de visão, sem tapar a vista da frente.
  - Laterais: 35–45° para cada lado e 10–15° para baixo.
- Tamanho angular, visto do `EyePoint`:
  - Central: cerca de 30° de largura.
  - Laterais: cerca de 40° de largura.
  - Exemplo: a 0,8 m do olho, uma lateral tem cerca de 0,6 × 0,3 m.
- Nada de colunas ou vidro entre o olho e as telas.
