# Esquadrão Z no Unity: passo a passo

A pasta `Assets\EsquadraoZ\Scripts` tem o jogo inteiro: base 3D isométrica, prédios, recursos, obras com tempo, aceleradores, treino, missão guia, diária, missões, correio, loja e a batalha 3D com portais, zumbis e chefão.
**O jogo se monta sozinho quando você aperta Play.** Não precisa montar cena.

---

## 1. Instalar o Unity (uma vez)

1. Baixe o **Unity Hub**: https://unity.com/download e entre com uma conta gratuita (licença **Personal**).
2. No Hub: **Installs > Install Editor** e escolha a versão **Unity 6 LTS** (a recomendada).
3. Na lista de módulos, marque **Android Build Support** com **OpenJDK** e **Android SDK & NDK Tools**.
   Precisa de uns 15 a 20 GB livres.

## 2. Criar o projeto

1. No Hub: **Projects > New project**, template **Universal 3D**.
2. Nome: `EsquadraoZ`, local: `Documentos`. Clique em **Create project**.
3. Com o projeto aberto: **Edit > Project Settings > Player > Other Settings**.
   Em **Active Input Handling**, escolha **Both**. O Unity vai pedir para reiniciar: aceite.

## 3. Colocar o jogo dentro do projeto

1. Copie a pasta `Documentos\EsquadraoZ-Unity\Assets\EsquadraoZ`
2. Cole dentro de `Documentos\EsquadraoZ\Assets\` (a pasta Assets do projeto novo).
3. Volte ao Unity e espere ele compilar (barrinha no canto de baixo).

## 4. Testar no PC

1. Na aba **Game**, no menu de resolução (onde está "Free Aspect"), clique em **+** e crie **1080 x 1920**. Selecione.
2. Aperte **Play** (▶ no topo).
3. Arraste o mapa com o mouse, use a rodinha para zoom e clique nos prédios.

**Se aparecer erro vermelho na aba Console**, tire uma foto da tela e me mande. Eu corrijo.

## 5. Modelos 3D gratuitos (opcional, deixa bem mais bonito)

Sem modelos, o jogo desenha os prédios com blocos coloridos. Para trocar por modelos 3D:

1. Baixe pacotes gratuitos com licença **CC0** (uso comercial liberado), por exemplo em **kenney.nl/assets** (procure "City Kit", "Survival Kit", "Tower Defense Kit") e **quaternius.com**. Confira a licença na página de cada pacote.
2. Crie estas pastas dentro de `Assets\EsquadraoZ\`:
   `Resources\EsquadraoZ\qg`, `fazenda`, `mina`, `mercado`, `armazem`, `quartel`, `arvore`, `tanque`
3. Coloque **um** modelo (.fbx ou .obj) em cada pasta. O jogo ajusta o tamanho sozinho.

## 6. Gerar o app Android

1. **File > Build Profiles** (ou Build Settings) > **Android** > **Switch Platform**.
2. **Edit > Project Settings > Player** (aba Android):
   - Company Name e Product Name: `Esquadrão Z`
   - **Package Name**: `com.esquadraoz.jogo` (não muda mais depois de publicar)
   - **Default Orientation**: Portrait
   - **Scripting Backend**: IL2CPP, **Target Architectures**: ARM64 (exigido pela Play Store)
   - **Publishing Settings > Keystore Manager**: crie uma keystore nova. **Guarde o arquivo e a senha em dois lugares seguros**: sem eles você não atualiza o jogo.
3. Para testar no celular: ligue o celular no cabo com **Depuração USB** ativa e use **Build And Run** (gera um .apk e instala).
4. Para a loja: marque **Build App Bundle (Google Play)** e clique em **Build**. Sai um arquivo `.aab`.

## 7. Compras de verdade (Google Play)

1. **Window > Package Manager > Unity Registry**, procure **In-App Purchasing** e instale a **versão 4.x**.
2. Em **Project Settings > Player > Other Settings > Scripting Define Symbols**, confirme que existe `UNITY_PURCHASING`. Se não existir, adicione e clique em Apply.
3. Na **Play Console**, crie os produtos com estes IDs exatos:

| ID | Tipo | Preço |
|---|---|---|
| gems_80 | consumível | R$ 4,90 |
| gems_500 | consumível | R$ 24,90 |
| gems_1200 | consumível | R$ 49,90 |
| gems_2600 | consumível | R$ 99,90 |
| monthly_pass | consumível | R$ 19,90 |
| starter_pack | não consumível | R$ 9,90 |
| no_ads | não consumível | R$ 14,90 |

4. As compras só funcionam com o app enviado para um teste na Play Console (o teste interno já serve). Adicione seu e-mail em **Teste de licença** para testar sem ser cobrado.

Sem o pacote instalado, a loja continua em **modo teste**, que simula a compra.

## 8. Anúncios

O botão "Dobrar moedas" está em modo teste (simula um anúncio de 3 segundos). O ponto para ligar o **AdMob** ou o **LevelPlay** é a função `ShowRewarded` em `Scripts\Store.cs`. Faço essa parte quando o jogo estiver rodando no seu PC.

---

## Arquivos

| Arquivo | O que faz |
|---|---|
| Game.cs | Liga tudo quando aperta Play |
| GameData.cs | Prédios, custos, tempos, salvamento, missões, diária, produtos da loja |
| BaseWorld.cs | Mapa 3D, câmera, arrastar, zoom e toque nos prédios |
| MainUI.cs | Topo, botões, abas, janelas dos prédios, loja |
| Battle.cs | Batalha 3D |
| Store.cs | Google Play (Unity IAP) e anúncios |
| UI.cs | Ferramentas de interface e sons |
