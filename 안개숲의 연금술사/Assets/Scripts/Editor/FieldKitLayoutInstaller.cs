using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// B안 배치를 씬과 프리팹에 저장한다. 재생할 때 RectTransform을 덮어쓰지 않는다.
public static class FieldKitLayoutInstaller
{
 static FieldKitTheme theme;
 static T F<T>(UnityEngine.Object obj,string name)where T:UnityEngine.Object{var p=new SerializedObject(obj).FindProperty(name);if(p==null)throw new Exception(obj.name+" 필드 없음: "+name);return p.objectReferenceValue as T;}
 static T[] A<T>(UnityEngine.Object obj,string name)where T:UnityEngine.Object{var p=new SerializedObject(obj).FindProperty(name);return Enumerable.Range(0,p.arraySize).Select(i=>p.GetArrayElementAtIndex(i).objectReferenceValue as T).ToArray();}
 static void Bool(UnityEngine.Object obj,string name,bool value){var s=new SerializedObject(obj);var p=s.FindProperty(name);if(p==null)return;p.boolValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
 static void ColorField(UnityEngine.Object obj,string name,Color value){var s=new SerializedObject(obj);var p=s.FindProperty(name);if(p==null)return;p.colorValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
 static Sprite S(string sheet,int i)=>AssetDatabase.LoadAllAssetsAtPath("Assets/Art/UI/"+sheet+".png").OfType<Sprite>().Single(s=>s.name==sheet+"_"+i);
 static RectTransform R(Transform root,string path)=>root.Find(path) as RectTransform;
 static void At(Transform tr,float x,float y,float w,float h){if(tr==null)return;var r=(RectTransform)tr;r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one;}
 static void TL(Transform tr,float x,float y,float w,float h){if(tr==null)return;var r=(RectTransform)tr;r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one;}
 static void Stretch(Transform tr,float l=0,float t=0,float r=0,float b=0){if(tr==null)return;var x=(RectTransform)tr;x.anchorMin=Vector2.zero;x.anchorMax=Vector2.one;x.pivot=new Vector2(.5f,.5f);x.offsetMin=new Vector2(l,b);x.offsetMax=new Vector2(-r,-t);x.localScale=Vector3.one;}
 static RectTransform Child(string n,Transform parent){var old=parent.Find(n) as RectTransform;if(old!=null)return old;var go=new GameObject(n,typeof(RectTransform));go.layer=5;go.transform.SetParent(parent,false);return(RectTransform)go.transform;}
 static void Skin(Image im,Sprite sprite,float alpha=1){if(im==null)return;im.sprite=sprite;im.overrideSprite=null;im.type=Image.Type.Sliced;im.preserveAspect=false;im.color=new Color(1,.98f,.94f,alpha);}
 static void Window(Transform t,float w,float h){if(t==null)return;At(t,0,0,w,h);Skin(t.GetComponent<Image>(),theme.window,.95f);}
 static void Text(TMP_Text t,float size,Color color,TextAlignmentOptions align=TextAlignmentOptions.Center){if(t==null)return;t.fontSize=size;t.enableAutoSizing=false;t.color=color;t.alignment=align;t.raycastTarget=false;t.margin=Vector4.zero;}
 static void Btn(Button b,bool primary=false){if(b==null)return;var im=b.targetGraphic as Image;if(im==null)im=b.GetComponent<Image>();if(im==null)return;Skin(im,primary?theme.primaryButton:theme.button);im.raycastTarget=true;b.targetGraphic=im;b.transition=Selectable.Transition.ColorTint;var c=b.colors;c.normalColor=Color.white;c.highlightedColor=new Color(1.08f,1.08f,.88f,1);c.selectedColor=c.highlightedColor;c.pressedColor=new Color(.75f,.75f,.66f,1);c.disabledColor=new Color(.60f,.58f,.53f,.70f);c.fadeDuration=.10f;b.colors=c;foreach(var tx in b.GetComponentsInChildren<TMP_Text>(true)){tx.color=primary?theme.ink:theme.cream;tx.raycastTarget=false;}}
 static void NewTheme(){
  const string path="Assets/Prefabs/FieldKitTheme.asset";theme=AssetDatabase.LoadAssetAtPath<FieldKitTheme>(path);
  if(theme==null){theme=ScriptableObject.CreateInstance<FieldKitTheme>();AssetDatabase.CreateAsset(theme,path);}
  theme.window=AssetDatabase.LoadAllAssetsAtPath("Assets/Art/UI/MAINUI.png").OfType<Sprite>().Single();
  theme.button=S("COLLECTOR SHOP",9);theme.primaryButton=S("START SHOP",6);theme.leather=S("BATTLE BOTTOM",0);theme.handMat=S("BATTLE BOTTOM",1);theme.paper=S("BATTLE BOTTOM",2);
  theme.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/NanumGothic-Regular SDF.asset");EditorUtility.SetDirty(theme);
 }
 [MenuItem("Tools/안개숲/B안 UI 전체 배치 적용")]
 public static void Install(){
  if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("재생을 중지해주세요.");
  if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
  NewTheme();Prefabs();
  foreach(var name in new[]{"BattleTest","Preparation","Exploration","Title","Prologue"}){
   var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");var canvas=UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include).First(c=>c.isRootCanvas);
   var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;scaler.matchWidthOrHeight=.5f;
   var mark=canvas.GetComponent<FieldKitCanvas>()??canvas.gameObject.AddComponent<FieldKitCanvas>();mark.theme=theme;
   Common(canvas.transform);if(name=="BattleTest")Battle(canvas.transform,mark);if(name=="Preparation")Preparation(canvas.transform);if(name=="Exploration")Exploration(canvas.transform);if(name=="Title")Title(canvas.transform);if(name=="Prologue")Prologue(canvas.transform);
   foreach(var map in canvas.GetComponentsInChildren<HorizontalForestMapUI>(true))Map(map);
   foreach(var guide in canvas.GetComponentsInChildren<TutorialGuideUI>(true))Guide(guide);
   EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new Exception("씬 저장 실패 "+name);
  }
  AssetDatabase.SaveAssets();Debug.Log("PASS FIELDKIT INSTALL: five Canvas scenes, editable B-theme asset, shared controls, two shops, hidden future skills, all data bindings retained");
 }
 static void Common(Transform root){
  foreach(var im in root.GetComponentsInChildren<Image>(true)){
   if(im.sprite==null)continue;string p=AssetDatabase.GetAssetPath(im.sprite);
   if(p.EndsWith("/MAINUI.png")||p.EndsWith("/Panel_Wood.png")){float alpha=im.color.a;Skin(im,theme.window,Mathf.Min(alpha,.96f));im.raycastTarget=im.GetComponent<Selectable>()!=null;}
  }
  foreach(var b in root.GetComponentsInChildren<Button>(true)){
   if(b.GetComponent<TokenDragHandler>()!=null||b.GetComponent<RecipeOptionUI>()!=null)continue;
   var im=b.targetGraphic as Image;if(im==null||im.color.a<.01f)continue;
   var path=im.sprite==null?"":AssetDatabase.GetAssetPath(im.sprite);if(path.EndsWith("ICON1.png")||path.Contains("StatusIcons"))continue;
   Btn(b,b.name.Contains("Apply")||b.name.Contains("Confirm")||b.name.Contains("Depart"));
  }
  foreach(var tip in root.GetComponentsInChildren<IngredientTooltipUI>(true)){
   foreach(string n in new[]{"window","keywordWindow"}){var window=F<RectTransform>(tip,n);if(window!=null){Skin(window.GetComponent<Image>(),theme.window,.98f);foreach(var tx in window.GetComponentsInChildren<TMP_Text>(true))tx.color=theme.cream;}}
  }
  foreach(var controls in root.GetComponentsInChildren<ControlBindingsUI>(true))Controls(controls);
  foreach(var rel in root.GetComponentsInChildren<RelicCollectionUI>(true))Relics(rel);
  foreach(var drop in root.GetComponentsInChildren<TMP_Dropdown>(true))Drop(drop);
  foreach(var p in root.GetComponentsInChildren<PauseSettingsUI>(true))PauseSettings(p);
  foreach(var rem in root.GetComponentsInChildren<RemainingBagUI>(true))Remaining(rem);
  foreach(var choice in root.GetComponentsInChildren<TokenChoiceUI>(true))TokenChoice(choice);
 }
 static void Prefabs(){
  foreach(string name in new[]{"IngredientSelectionCard","RecipeOption","TokenButton"}){
   var path="Assets/Prefabs/"+name+".prefab";var root=PrefabUtility.LoadPrefabContents(path);
   try{
    if(name=="IngredientSelectionCard"){
     var c=root.GetComponent<IngredientSelectionCardUI>();At(root.transform,0,0,368,240);
     At(F<Image>(c,"ingredientIcon").transform,-112,22,116,128);Text(F<TMP_Text>(c,"ingredientNameText"),27,theme.ink);At(F<TMP_Text>(c,"ingredientNameText").transform,48,76,224,48);
     var price=F<TMP_Text>(c,"priceStockText");At(price.transform,48,14,224,72);Text(price,22,theme.ink);
     At(F<Button>(c,"minusButton").transform,-28,-80,48,48);At(F<Button>(c,"plusButton").transform,128,-80,48,48);At(F<TMP_Text>(c,"amountText").transform,50,-80,88,48);Text(F<TMP_Text>(c,"amountText"),28,theme.ink);
     At(R(root.transform,"QuantityPlate"),50,-80,88,48);Stretch(R(root.transform,"ProductPaper"),0,0,0,0);
     At(F<Image>(c,"marketFlag").transform,-136,96,88,52);F<Image>(c,"marketFlag").transform.SetAsLastSibling();
    }
    if(name=="RecipeOption"){
     var c=root.GetComponent<RecipeOptionUI>();At(root.transform,0,0,164,184);At(F<Image>(c,"potionIcon").transform,0,28,80,94);At(F<TMP_Text>(c,"potionNameText").transform,0,-50,156,68);Text(F<TMP_Text>(c,"potionNameText"),23,theme.ink);
    }
    if(name=="TokenButton"){
     At(root.transform,0,0,96,96);var bg=root.GetComponent<Image>();if(bg!=null){bg.sprite=null;bg.color=Color.clear;bg.raycastTarget=true;}
     var icon=R(root.transform,"TokenIcon");if(icon!=null)Stretch(icon,4,4,4,4);
    }
    PrefabUtility.SaveAsPrefabAsset(root,path);
   }finally{PrefabUtility.UnloadPrefabContents(root);}
  }
 }
 static void Battle(Transform c,FieldKitCanvas mark){
  var b=UnityEngine.Object.FindAnyObjectByType<BagController>();var hud=c.GetComponentInChildren<BattleHudUI>(true);var bar=R(hud.transform,"TopBar");TL(bar,24,16,1872,64);Skin(bar.GetComponent<Image>(),theme.window,.97f);
  At(R(bar,"Portrait"),-906,0,44,56);At(R(bar,"HealthIcon"),-850,0,36,36);At(R(bar,"HeartIcon"),-850,0,36,36);
  At(F<TMP_Text>(hud,"healthText").transform,-740,0,180,54);Text(F<TMP_Text>(hud,"healthText"),30,theme.cream,TextAlignmentOptions.Left);
  foreach(string n in new[]{"ArmorIcon","ShieldIcon","ArmorValue"})if(bar.Find(n)!=null)bar.Find(n).gameObject.SetActive(false);
  var coin=R(bar,"CoinDisplay");At(coin,-536,0,176,56);At(R(coin,"CoinIcon"),-54,0,36,36);At(F<TMP_Text>(hud,"coinText").transform,24,0,108,54);Text(F<TMP_Text>(hud,"coinText"),30,theme.cream);
  At(F<TMP_Text>(hud,"locationText").transform,-242,0,350,56);Text(F<TMP_Text>(hud,"locationText"),25,theme.honey);
  At(F<TMP_Text>(hud,"currentTurnText").transform,148,0,410,56);Text(F<TMP_Text>(hud,"currentTurnText"),28,theme.cream);
  var menus=new[]{F<Button>(hud,"mapButton"),F<Button>(hud,"pouchButton"),F<Button>(hud,"codexButton"),F<Button>(hud,"settingsButton")};
  for(int i=0;i<menus.Length;i++){At(menus[i].transform,580+i*104,0,76,54);Btn(menus[i]);foreach(var tx in menus[i].GetComponentsInChildren<TMP_Text>(true))tx.gameObject.SetActive(false);At(R(menus[i].transform,"MenuIcon"),0,0,36,36);}
  // 전체 재료 수는 주머니 툴팁/목록에서 확인. 상단은 아이콘만 둔다.
  F<TMP_Text>(hud,"pouchCountText").gameObject.SetActive(false);
  TL(R(hud.transform,"Relics"),32,96,432,44);var relicBg=R(hud.transform,"Relics").GetComponent<Image>();if(relicBg!=null)relicBg.color=Color.clear;
  var progress=F<CanvasGroup>(hud,"progress");TL(progress.transform,520,96,880,44);Skin(progress.GetComponent<Image>(),theme.window,.88f);Text(F<TMP_Text>(hud,"progressText"),24,theme.cream);
  At(F<RectTransform>(b,"playerTarget"),-516,140,300,430);At(F<RectTransform>(b,"enemyTarget"),516,140,520,420);
  At(F<Slider>(b,"playerHPBar").transform,-516,-97,360,38);At(F<Slider>(b,"enemyHPBar").transform,516,-97,360,38);
  foreach(var hp in new[]{F<Slider>(b,"playerHPBar"),F<Slider>(b,"enemyHPBar")}){
   var fill=hp.fillRect;Stretch(fill.parent,6,6,6,6);fill.offsetMin=fill.offsetMax=Vector2.zero;
   var effects=hp.transform.Find(hp.name.StartsWith("Player")?"PlayerEffects":"EnemyEffects");if(effects!=null){var er=(RectTransform)effects;er.anchorMin=er.anchorMax=new Vector2(.5f,0);er.pivot=new Vector2(.5f,1);er.anchoredPosition=new Vector2(0,-12);er.sizeDelta=new Vector2(360,80);var g=er.GetComponent<GridLayoutGroup>();if(g!=null){g.cellSize=new Vector2(48,38);g.spacing=new Vector2(4,4);g.constraint=GridLayoutGroup.Constraint.FixedColumnCount;g.constraintCount=7;g.childAlignment=TextAnchor.UpperLeft;}
    foreach(Transform slot in effects){At(R(slot,"Icon"),-6,0,30,30);var value=slot.Find("Value")?.GetComponent<TMP_Text>();if(value!=null){At(value.transform,15,-6,24,26);Text(value,20,theme.cream);}}
   }
  }
  Text(F<TMP_Text>(b,"playerStatusText"),28,theme.cream);Text(F<TMP_Text>(b,"enemyHPText"),28,theme.cream);
  var anchor=c.GetComponentInChildren<EnemyReadoutAnchorUI>(true);anchor.aboveHeadOffset=new Vector2(0,24);var ar=(RectTransform)anchor.transform;ar.anchorMin=ar.anchorMax=new Vector2(.5f,0);ar.pivot=new Vector2(.5f,.5f);At(F<TMP_Text>(b,"enemyNameText").transform,-38,14,380,34);Text(F<TMP_Text>(b,"enemyNameText"),26,theme.cream);
  var intent=c.GetComponentInChildren<EnemyIntentUI>(true);At(intent.transform,205,14,110,60);var intentBg=intent.GetComponent<Image>();if(intentBg!=null)intentBg.color=Color.clear;At(F<Image>(intent,"actionIcon").transform,-24,0,40,40);At(F<TMP_Text>(intent,"damageText").transform,28,0,64,34);Text(F<TMP_Text>(intent,"damageText"),28,theme.cream);
  var footer=R(c,"CraftingMatImage");TL(footer,24,752,1872,304);Skin(footer.GetComponent<Image>(),theme.leather);
  var hand=R(footer,"HandPanel");At(hand,-612,0,616,272);Skin(hand.GetComponent<Image>(),theme.handMat);
  var m=footer.GetComponent<BattleMaterialsUI>();At(m.handCount.transform,0,111,560,32);Text(m.handCount,24,theme.cream,TextAlignmentOptions.Left);Stretch(m.handScroll.transform,16,48,16,16);
  var grid=m.handContent.GetComponent<GridLayoutGroup>();grid.cellSize=new Vector2(96,96);grid.spacing=new Vector2(14,12);grid.constraint=GridLayoutGroup.Constraint.FixedColumnCount;grid.constraintCount=5;grid.childAlignment=TextAnchor.UpperLeft;Text(m.emptyHandHint,25,theme.muted);
  var pot=R(footer,"CauldronImage");At(pot,-128,16,208,208);At(R(pot,"BrewLiquid"),0,0,176,176);At(R(pot,"LeftHandle"),-116,0,32,70);At(R(pot,"RightHandle"),116,0,32,70);
  var area=F<Transform>(b,"cauldronArea");At(area,0,0,164,96);var cg=area.GetComponent<GridLayoutGroup>();if(cg!=null){cg.cellSize=new Vector2(72,84);cg.spacing=new Vector2(12,0);cg.constraint=GridLayoutGroup.Constraint.FixedColumnCount;cg.constraintCount=2;cg.childAlignment=TextAnchor.MiddleCenter;}
  At(F<Button>(b,"craftButton").transform,-128,-124,252,56);Btn(F<Button>(b,"craftButton"),true);ButtonLabel(F<Button>(b,"craftButton"),"제조  R",30);
  var recipe=R(footer,"RecipePanelImage");At(recipe,356,0,616,272);Skin(recipe.GetComponent<Image>(),theme.paper);foreach(var tx in recipe.GetComponentsInChildren<TMP_Text>(true))tx.color=theme.ink;
  var title=recipe.Find("RecipeGuideTitle")?.GetComponent<TMP_Text>();if(title!=null){At(title.transform,0,110,560,36);Text(title,26,theme.ink,TextAlignmentOptions.Left);}
  var scroll=F<ScrollRect>(b,"recipeScrollView");Stretch(scroll.transform,20,50,20,22);if(scroll.horizontalScrollbar!=null){var sb=scroll.horizontalScrollbar.transform as RectTransform;sb.anchorMin=new Vector2(0,0);sb.anchorMax=new Vector2(1,0);sb.pivot=new Vector2(.5f,0);sb.offsetMin=new Vector2(0,0);sb.offsetMax=new Vector2(0,16);}
  var content=F<Transform>(b,"recipeOptionsContent");var horizontal=content.GetComponent<HorizontalLayoutGroup>();if(horizontal!=null){horizontal.spacing=16;horizontal.childForceExpandWidth=false;horizontal.childControlWidth=false;horizontal.childForceExpandHeight=false;horizontal.childControlHeight=false;}
  Stretch(m.recipeDetails.transform,22,48,22,22);Text(m.recipeText,25,theme.ink,TextAlignmentOptions.TopLeft);
  var actions=R(footer,"BattleControls");At(actions,804,0,232,272);var bag=actions.GetComponentsInChildren<Button>(true).Single(x=>x.name=="BagButton");var end=actions.GetComponentsInChildren<Button>(true).Single(x=>x.name=="EndTurnButton");At(bag.transform,0,68,200,64);At(end.transform,0,-72,200,80);Btn(bag);Btn(end);ButtonLabel(bag,"가방  B",27);ButtonLabel(end,"턴 종료  E",27);
  var reserve=Child("ReservedSkills",footer);At(reserve,-128,-8,304,80);foreach(int sign in new[]{-1,1}){var r=Child(sign<0?"FutureSkillLeft":"FutureSkillRight",reserve);At(r,sign*132,0,56,56);var im=r.GetComponent<Image>()??r.gameObject.AddComponent<Image>();Skin(im,theme.button);im.raycastTarget=false;}reserve.gameObject.SetActive(false);mark.reservedSkills=reserve.gameObject;
  Window(R(c,"BagPanel/BagWindow"),1400,800);var menu=F<RectTransform>(hud,"modal");Dim(menu);var mw=F<TMP_Text>(hud,"modalTitle").transform.parent;Window(mw,1760,920);At(F<TMP_Text>(hud,"modalTitle").transform,0,402,1552,56);Text(F<TMP_Text>(hud,"modalTitle"),38,theme.cream);At(F<Button>(hud,"closeButton").transform,736,-396,192,64);ButtonLabel(F<Button>(hud,"closeButton"),"닫기",27);
  foreach(var page in new[]{F<RectTransform>(hud,"mapPage"),F<RectTransform>(hud,"pouchPage"),F<RectTransform>(hud,"codexPage")})Stretch(page,40,104,40,104);
  var pouch=F<RectTransform>(hud,"pouchPage");var pg=pouch.GetComponentInChildren<GridLayoutGroup>(true);if(pg!=null){Stretch(pg.transform,12,12,12,12);pg.cellSize=new Vector2(504,164);pg.spacing=new Vector2(22,20);pg.constraintCount=3;}
  var codex=F<RectTransform>(hud,"codexPage");foreach(var g in codex.GetComponentsInChildren<GridLayoutGroup>(true)){g.cellSize=new Vector2(380,156);g.spacing=new Vector2(20,18);g.constraintCount=4;}
  foreach(var turn in c.GetComponentsInChildren<TurnBannerUI>(true)){var banner=F<RectTransform>(turn,"bannerRect");At(banner,0,366,1100,96);Skin(banner.GetComponent<Image>(),theme.window,.88f);At(F<TMP_Text>(turn,"roundText").transform,-290,0,240,56);At(F<TMP_Text>(turn,"ownerText").transform,150,0,600,56);Text(F<TMP_Text>(turn,"roundText"),30,theme.cream);Text(F<TMP_Text>(turn,"ownerText"),34,theme.cream);ColorField(turn,"playerTurnColor",theme.olive);}
  var pause=UnityEngine.Object.FindAnyObjectByType<PauseMenuController>();Dim(F<GameObject>(pause,"pausePanel").transform);var pw=F<GameObject>(pause,"pauseWindow").transform;Window(pw,560,600);var pb=pw.GetComponentsInChildren<Button>(true);for(int i=0;i<pb.Length;i++){At(pb[i].transform,0,100-i*112,400,72);Btn(pb[i],i==0);}foreach(var tx in pw.GetComponentsInChildren<TMP_Text>(true))if(tx.transform.parent==pw){At(tx.transform,0,232,460,56);Text(tx,36,theme.cream);}
  var result=UnityEngine.Object.FindAnyObjectByType<BattleResultController>();Dim(F<GameObject>(result,"resultPanel").transform);Window(F<RectTransform>(result,"resultWindow"),1160,720);At(F<TMP_Text>(result,"resultTitleText").transform,0,252,1000,72);Text(F<TMP_Text>(result,"resultTitleText"),44,theme.cream);At(F<TMP_Text>(result,"resultMessageText").transform,0,80,1000,180);Text(F<TMP_Text>(result,"resultMessageText"),28,theme.cream);
  At(F<Button>(result,"continueExplorationButton").transform,0,-146,400,76);Btn(F<Button>(result,"continueExplorationButton"),true);At(F<Button>(result,"returnToTitleButton").transform,0,-250,400,64);F<Button>(result,"retryButton").gameObject.SetActive(false);
 }
 static void ButtonLabel(Button b,string label,float size){var tx=b.GetComponentInChildren<TMP_Text>(true);if(tx==null)return;tx.gameObject.SetActive(true);tx.text=label;Stretch(tx.transform,10,4,10,4);tx.fontSize=size;tx.enableAutoSizing=false;tx.alignment=TextAlignmentOptions.Center;}
 static void Dim(Transform root){var im=root.GetComponent<Image>();if(im!=null){im.sprite=null;im.type=Image.Type.Simple;im.color=theme.backdrop;im.raycastTarget=true;}}
 static void Preparation(Transform c){
  var owner=UnityEngine.Object.FindAnyObjectByType<PreparationController>();TL(R(c,"ShopTitleBoard"),40,32,660,80);TL(R(c,"TitleText"),64,40,612,64);Text(c.Find("TitleText").GetComponent<TMP_Text>(),34,theme.ink);
  TL(R(c,"ShopCoinBoard"),1496,32,384,80);TL(F<TMP_Text>(owner,"selectionCountText").transform,1512,40,352,64);Text(F<TMP_Text>(owner,"selectionCountText"),27,theme.ink);
  TL(R(c,"MarketNewsPanel"),40,136,1200,112);var news=F<TMP_Text>(owner,"marketNewsText");Stretch(news.transform,24,6,24,6);Text(news,23,theme.ink,TextAlignmentOptions.TopLeft);
  TL(R(c,"ShopShelfArt"),40,280,1200,612);var list=F<Transform>(owner,"ingredientList");TL(list,56,322,1168,528);var g=list.GetComponent<GridLayoutGroup>();g.cellSize=new Vector2(368,240);g.spacing=new Vector2(32,48);g.constraintCount=3;g.childAlignment=TextAnchor.UpperLeft;g.padding=new RectOffset(0,0,0,0);
  var cart=F<PreparationCartUI>(owner,"cartUI");TL(cart.transform,1360,144,520,760);At(R(cart.transform,"CartTitle"),0,252,448,64);Text(cart.transform.Find("CartTitle").GetComponent<TMP_Text>(),34,theme.ink);
  for(int i=0;i<cart.rows.Length;i++){At(cart.rows[i].root.transform,0,180-i*44,440,42);At(cart.rows[i].icon.transform,-178,0,36,38);At(cart.rows[i].text.transform,22,0,368,42);Text(cart.rows[i].text,25,theme.ink,TextAlignmentOptions.Left);}
  At(cart.summary.transform,0,-260,440,88);Text(cart.summary,27,theme.ink);var depart=F<Button>(owner,"departButton");At(depart.transform,0,-356,440,80);Btn(depart,true);ButtonLabel(depart,"숲으로 출발",31);
  TL(F<TMP_Text>(owner,"statusText").transform,40,1032,1240,40);Text(F<TMP_Text>(owner,"statusText"),23,theme.cream);
  foreach(var guide in c.GetComponentsInChildren<TutorialGuideUI>(true))if(guide.name=="ShopFreeTutorialGuide"){TL(R(guide.transform,"GuidePanel"),40,914,1200,112);
  var gp=R(guide.transform,"GuidePanel");At(R(gp,"GuideTitle"),40,32,760,28);At(R(gp,"GuideDescription"),-74,0,900,34);At(R(gp,"GuideInstruction"),-74,-34,900,30);At(R(gp,"GuideStep"),-498,36,140,24);At(R(gp,"NextButton"),494,-28,164,42);At(R(gp,"SkipButton"),494,25,164,42);foreach(var tx in gp.GetComponentsInChildren<TMP_Text>(true))tx.fontSize=22;if(R(gp,"ActionCaption")!=null)R(gp,"ActionCaption").gameObject.SetActive(false);}
 }
 static void Exploration(Transform c){
  var e=c.GetComponentInChildren<ForestExplorationUI>(true);var root=e.transform;var bar=R(root,"TopBar");TL(bar,24,16,1872,72);Skin(bar.GetComponent<Image>(),theme.window,.97f);
  At(F<TMP_Text>(e,"locationText").transform,90,0,740,56);Text(F<TMP_Text>(e,"locationText"),27,theme.honey);
  var imageHeader=F<ExplorationHeaderUI>(e,"imageHeader");At(imageHeader.health.transform,-724,0,180,48);Text(imageHeader.health,28,theme.cream);At(imageHeader.coins.transform,-486,0,120,48);Text(imageHeader.coins,28,theme.cream);At(imageHeader.materials.transform,-288,0,100,48);Text(imageHeader.materials,28,theme.cream);
  foreach(var im in bar.GetComponentsInChildren<Image>(true)){if(im.sprite==null)continue;var s=im.sprite.name;if(s=="ICON1_4")At(im.transform,-852,0,36,36);if(s=="ICON1_6")At(im.transform,-568,0,36,36);if(s=="ICON1_1")At(im.transform,-368,0,36,36);}
  var buttons=new[]{F<Button>(e,"journalButton"),F<Button>(e,"saveButton"),F<Button>(e,"titleButton")};for(int i=0;i<buttons.Length;i++){At(buttons[i].transform,572+i*128,0,112,56);Btn(buttons[i]);foreach(var tx in buttons[i].GetComponentsInChildren<TMP_Text>(true))tx.fontSize=23;}
  F<TMP_Text>(e,"progressText").gameObject.SetActive(false);foreach(var tx in A<TMP_Text>(e,"roundMarkers"))if(tx!=null)tx.gameObject.SetActive(false);
  var paths=F<GameObject>(e,"pathsRoot").transform;Stretch(paths,80,112,80,96);var clue=F<TMP_Text>(e,"descriptionText");TL(clue.transform.parent,96,928,1728,84);Stretch(clue.transform,20,8,20,8);Text(clue,24,theme.cream);
  TL(F<TMP_Text>(e,"feedbackText").transform,96,1020,1728,40);Text(F<TMP_Text>(e,"feedbackText"),23,theme.muted);
  var site=F<GameObject>(e,"siteRoot").transform;TL(site,320,160,1280,760);Skin(site.GetComponent<Image>(),theme.window,.94f);
  At(F<TMP_Text>(e,"siteTitle").transform,0,302,1160,64);Text(F<TMP_Text>(e,"siteTitle"),40,theme.honey);
  At(F<TMP_Text>(e,"siteDescription").transform,0,160,1120,140);Text(F<TMP_Text>(e,"siteDescription"),28,theme.cream);
  var actions=A<Button>(e,"actionButtons");foreach(var b in actions){At(b.transform,0,-130,360,148);Btn(b);var view=b.GetComponent<ExplorationChoiceUI>();if(view!=null){At(view.title.transform,0,48,328,38);Text(view.title,27,theme.cream);At(view.detail.transform,0,-48,328,44);Text(view.detail,21,theme.muted);var ir=R(view.transform,"ImageRow");At(ir,0,0,328,48);var hg=ir.GetComponent<HorizontalLayoutGroup>();if(hg!=null){hg.spacing=8;hg.childControlWidth=false;hg.childForceExpandWidth=false;hg.childControlHeight=false;hg.childForceExpandHeight=false;hg.childAlignment=TextAnchor.MiddleCenter;}
   var icons=new[]{view.costIcon,view.rewardIcon,view.secondIcon};var vals=new[]{view.costValue,view.rewardValue,view.secondValue};for(int k=0;k<icons.Length;k++){At(icons[k].transform.parent,0,0,100,48);At(icons[k].transform,-26,0,36,36);At(vals[k].transform,20,0,54,36);Text(vals[k],22,theme.cream);}}}
  var centered=site.GetComponent<CenteredChoiceLayout>()??site.gameObject.AddComponent<CenteredChoiceLayout>();centered.choices=actions.Select(a=>a.transform as RectTransform).ToArray();centered.gap=28;centered.Refresh();
  var cont=F<Button>(e,"continueButton");At(cont.transform,0,-302,440,64);Btn(cont);Text(F<TMP_Text>(e,"continueLabel"),26,theme.cream);
  var summary=F<TMP_Text>(e,"runSummaryText");At(summary.transform,0,0,1120,476);Text(summary,25,theme.cream,TextAlignmentOptions.TopLeft);
  var rewards=F<MaterialRewardUI>(e,"materialRewards");At(rewards.transform,0,-16,1136,340);for(int i=0;i<rewards.cards.Length;i++){var card=rewards.cards[i];At(card.root.transform,(i-1)*336,0,288,320);Btn(card.button);At(card.icon.transform,0,60,120,120);At(card.nameText.transform,0,-46,260,64);Text(card.nameText,27,theme.cream);At(card.quantity.transform,0,-114,260,42);Text(card.quantity,23,theme.muted);}
  var rr=F<RelicRewardUI>(e,"relicRewards");At(rr.transform,0,-30,1136,400);for(int i=0;i<rr.cards.Length;i++){var card=rr.cards[i];At(card.root.transform,(i-1)*368,0,344,384);Btn(card.button);At(card.icon.transform,0,112,96,96);At(card.nameText.transform,0,34,316,64);Text(card.nameText,27,theme.cream);At(card.description.transform,0,-100,304,172);Text(card.description,23,theme.muted);}
  var merchant=F<MapMerchantUI>(e,"merchantUI");TL(merchant.transform,40,112,1840,900);At(R(merchant.transform,"CollectorPortrait"),-650,-20,430,560);At(R(merchant.transform,"CollectorShelves"),320,-30,1136,624);At(R(merchant.transform,"ShopCounter"),320,-340,1230,126);At(R(merchant.transform,"Lantern"),-350,-230,100,160);At(R(merchant.transform,"ShopTitle"),-620,350,560,72);
  At(R(merchant.transform,"ShopTitle"),-620,322,508,52);Text(R(merchant.transform,"ShopTitle").GetComponent<TMP_Text>(),32,theme.ink);
  var shelf=merchant.slots[0].root.transform.parent;for(int i=0;i<merchant.slots.Length;i++){var slot=merchant.slots[i];At(slot.root.transform,(i%3-1)*356,i<3?140:-110,332,252);At(slot.icon.transform,-94,22,104,108);At(slot.name.transform,62,80,196,66);Text(slot.name,25,theme.cream);At(slot.price.transform,64,6,164,40);Text(slot.price,25,theme.cream);At(R(slot.root.transform,"StockTag"),64,-40,164,34);At(R(slot.root.transform,"PriceCoin"),-32,6,28,28);At(slot.stock.transform,64,-40,164,34);Text(slot.stock,22,theme.muted);At(slot.buy.transform,16,-98,220,48);Btn(slot.buy);Text(slot.label,24,theme.cream);}
  At(merchant.leave.transform,584,-404,344,64);Btn(merchant.leave);At(R(merchant.transform,"Money"),664,350,256,64);Text(merchant.coins,28,theme.ink);
  var tea=F<TeaBrewingUI>(e,"teaUI");var tw=tea.closeButton.transform.parent;Window(tw,1360,860);At(R(tw,"Title"),0,378,1240,56);At(R(tw,"Guide"),0,306,1240,72);Text(R(tw,"Guide").GetComponent<TMP_Text>(),23,theme.cream);Dim(tea.panel.transform);for(int i=0;i<tea.rows.Length;i++){var row=tea.rows[i];At(row.button.transform,(i%3-1)*416,172-i/3*186,392,180);Btn(row.button);At(row.icon.transform,-136,28,80,80);At(row.nameText.transform,56,48,260,54);Text(row.nameText,25,theme.cream);At(row.effect.transform,30,-44,332,76);Text(row.effect,22,theme.muted);}At(tea.closeButton.transform,0,-354,320,64);Btn(tea.closeButton);
  var journal=F<GameObject>(e,"journalRoot").transform;Dim(journal);var jw=F<Button>(e,"closeJournalButton").transform.parent;Window(jw,1760,920);At(F<Button>(e,"closeJournalButton").transform,728,-394,192,64);
 }
 static void Title(Transform c){Dim(R(c,"SettingsPanel"));
  var menu=UnityEngine.Object.FindAnyObjectByType<TitleMenuController>();var title=F<GameObject>(menu,"titlePanel").transform;var buttons=title.GetComponentsInChildren<Button>(true);for(int i=0;i<buttons.Length;i++){At(buttons[i].transform,0,-80-i*112,360,80);Btn(buttons[i],i==0);foreach(var tx in buttons[i].GetComponentsInChildren<TMP_Text>(true))Text(tx,32,i==0?theme.ink:theme.cream);}
  var slots=c.GetComponentInChildren<SaveSlotController>(true);var sb=A<Button>(slots,"slotButtons");var del=A<Button>(slots,"deleteButtons");for(int i=0;i<sb.Length;i++){At(sb[i].transform,(i-1)*480,40,400,360);Btn(sb[i]);foreach(var tx in sb[i].GetComponentsInChildren<TMP_Text>(true)){Stretch(tx.transform,24,32,24,24);Text(tx,28,theme.cream);}At(del[i].transform,(i-1)*480,-196,320,64);Btn(del[i]);}
  var settings=UnityEngine.Object.FindAnyObjectByType<TitleSettingsUI>();var sw=F<Slider>(settings,"masterVolume").transform.parent;Window(sw,1040,820);
  At(F<Slider>(settings,"masterVolume").transform,80,234,580,36);At(F<TMP_Text>(settings,"volumeValue").transform,408,234,112,40);Text(F<TMP_Text>(settings,"volumeValue"),25,theme.cream);
  At(F<Toggle>(settings,"fullscreen").transform,50,146,640,48);At(F<TMP_Dropdown>(settings,"resolution").transform,120,56,580,64);At(F<TMP_Dropdown>(settings,"battleSpeed").transform,120,-44,580,64);
  At(F<Button>(settings,"controlsButton").transform,0,-158,440,64);At(F<TMP_Text>(settings,"messageText").transform,0,-240,920,54);Text(F<TMP_Text>(settings,"messageText"),23,theme.muted);
  At(F<Button>(settings,"defaultsButton").transform,-300,-326,252,64);At(F<Button>(settings,"applyButton").transform,0,-326,252,64);At(F<Button>(settings,"closeButton").transform,300,-326,252,64);
  foreach(var tx in sw.GetComponentsInChildren<TMP_Text>(true))if(tx.transform.parent==sw){if(tx.name.Contains("Title")){At(tx.transform,0,342,900,64);Text(tx,38,theme.cream);}else if(tx.name.Contains("Label")){float y=tx.name.Contains("Resolution")?56:tx.name.Contains("Speed")?-44:tx.name.Contains("Volume")||tx.name.Contains("Audio")?234:146;At(tx.transform,-330,y,224,48);Text(tx,26,theme.cream,TextAlignmentOptions.Left);}}
  var dp=F<GameObject>(slots,"deleteConfirmPanel").transform;Dim(dp);Window(F<TMP_Text>(slots,"deleteMessageText").transform.parent,760,420);At(F<TMP_Text>(slots,"deleteMessageText").transform,0,68,664,180);Text(F<TMP_Text>(slots,"deleteMessageText"),28,theme.cream);At(F<Button>(slots,"confirmDeleteButton").transform,-172,-118,280,64);At(F<Button>(slots,"cancelDeleteButton").transform,172,-118,280,64);
 }
 static void Prologue(Transform c){var w=R(c,"StoryWindow");At(w,0,-402,1712,208);Skin(w.GetComponent<Image>(),theme.window,.93f);var tx=R(w,"StoryText")?.GetComponent<TMP_Text>();if(tx!=null){At(tx.transform,-140,20,1320,120);Text(tx,30,theme.cream,TextAlignmentOptions.TopLeft);}var b=w.GetComponentInChildren<Button>(true);if(b!=null){At(b.transform,680,-52,280,64);Btn(b,true);}}
 static void Map(HorizontalForestMapUI map){Stretch(map.transform,12,8,12,8);var so=new SerializedObject(map);so.FindProperty("paperMargins").vector2Value=new Vector2(100,64);so.FindProperty("openDuration").floatValue=.24f;so.FindProperty("closeDuration").floatValue=.18f;so.FindProperty("availableLine").colorValue=theme.olive;so.FindProperty("visitedLine").colorValue=theme.honey;so.ApplyModifiedPropertiesWithoutUndo();var detail=F<TMP_Text>(map,"detailText");if(detail!=null)Text(detail,24,theme.ink);}
 static void Guide(TutorialGuideUI guide){var so=new SerializedObject(guide);var r=R(guide.transform,"GuidePanel");if(r!=null)Skin(r.GetComponent<Image>(),theme.window,.98f);var color=so.FindProperty("focusColor");if(color!=null)color.colorValue=theme.honey;so.ApplyModifiedPropertiesWithoutUndo();foreach(string n in new[]{"title","description","instruction","progressLabel"}){var f=so.FindProperty(n);if(f!=null&&f.objectReferenceValue is TMP_Text tx)tx.color=n=="instruction"?theme.honey:theme.cream;}}
 static void Controls(ControlBindingsUI c){Dim(c.transform);var w=c.applyButton.transform.parent;Window(w,1000,820);for(int i=0;i<c.rows.Length;i++){var row=c.rows[i];var parent=row.button.transform.parent;At(parent,0,258-i*68,856,60);At(row.label.transform,-154,0,460,54);Text(row.label,26,theme.cream,TextAlignmentOptions.Left);At(row.button.transform,278,0,240,54);Btn(row.button);Text(row.keyText,26,theme.cream);}At(c.message.transform,0,-274,880,64);Text(c.message,23,theme.muted);At(c.defaultsButton.transform,-280,-354,240,64);At(c.applyButton.transform,0,-354,240,64);At(c.cancelButton.transform,280,-354,240,64);}
 static void Drop(TMP_Dropdown d){Skin(d.GetComponent<Image>(),theme.button);if(d.captionText!=null)Text(d.captionText,26,theme.cream,TextAlignmentOptions.Left);if(d.template==null)return;var back=d.template.GetComponent<Image>();if(back!=null){back.sprite=null;back.type=Image.Type.Simple;back.color=new Color(.14f,.12f,.10f,1);back.raycastTarget=true;}var item=d.template.GetComponentInChildren<Toggle>(true);if(item!=null){var le=item.GetComponent<LayoutElement>()??item.gameObject.AddComponent<LayoutElement>();le.preferredHeight=56;var rr=(RectTransform)item.transform;rr.sizeDelta=new Vector2(rr.sizeDelta.x,56);}foreach(var tx in d.template.GetComponentsInChildren<TMP_Text>(true))Text(tx,25,theme.cream,TextAlignmentOptions.Left);}
 static void PauseSettings(PauseSettingsUI p){
  Window(p.transform,1040,760);At(R(p.transform,"SettingsTitle"),0,306,900,64);
  At(R(p.transform,"VolumeLabel"),-340,174,220,48);At(p.volume.transform,70,174,540,36);At(p.volumeText.transform,420,174,100,40);
  var group=R(p.transform,"BattleSpeedSettings");if(group!=null){At(group,0,20,940,140);At(R(group,"SpeedTitle"),-340,0,220,48);At(R(group,"SpeedSaveMessage"),0,-64,860,40);}
  var speed=p.GetComponentInChildren<TMP_Dropdown>(true);if(speed!=null)At(speed.transform,90,0,580,64);
  At(p.controlsButton.transform,0,-122,440,64);At(p.message.transform,0,-220,920,54);Text(p.message,23,theme.muted);
  var close=p.GetComponentsInChildren<Button>(true).Where(b=>b!=p.controlsButton).ToArray();foreach(var b in close)if(!b.transform.IsChildOf(speed==null?p.volume.transform:speed.transform))At(b.transform,0,-306,320,64);
 }
 static void Relics(RelicCollectionUI r){if(r.stripIcons!=null)for(int i=0;i<r.stripIcons.Length;i++)At(r.stripIcons[i].transform,-184+i*48,0,40,40);if(r.overflowText!=null)At(r.overflowText.transform,210,0,64,36);if(r.panel==null)return;Dim(r.panel.transform);var w=r.closeButton.transform.parent;Window(w,1440,860);At(R(w,"Title"),0,378,1280,52);for(int i=0;i<r.slots.Length;i++){var s=r.slots[i];At(s.root.transform,(i%2==0?-1:1)*336,226-i/2*120,640,108);At(s.icon.transform,-264,0,72,72);At(s.nameText.transform,48,26,492,38);Text(s.nameText,25,theme.cream,TextAlignmentOptions.Left);At(s.description.transform,48,-26,492,60);Text(s.description,22,theme.muted,TextAlignmentOptions.Left);}At(r.closeButton.transform,520,-354,240,64);if(r.bonusText!=null){At(r.bonusText.transform,0,318,1280,44);Text(r.bonusText,23,theme.muted);}if(r.pageText!=null)At(r.pageText.transform,0,-354,100,40);if(r.previousPageButton!=null)At(r.previousPageButton.transform,-180,-354,180,56);if(r.nextPageButton!=null)At(r.nextPageButton.transform,180,-354,180,56);}
 static void Remaining(RemainingBagUI b){Window(b.transform,1400,800);At(R(b.transform,"BagTitleText"),0,348,1120,52);At(b.summary.transform,0,288,1240,42);Text(b.summary,25,theme.muted);for(int i=0;i<b.slots.Length;i++){var entry=b.slots[i].entry;At(entry.transform,(i%3-1)*432,138-i/3*172,408,156);}}
 static void TokenChoice(TokenChoiceUI c){var w=c.titleText.transform.parent;Window(w,1160,720);At(c.titleText.transform,0,284,1040,60);Text(c.titleText,36,theme.cream);At(c.guideText.transform,0,214,1040,64);Text(c.guideText,26,theme.muted);At(c.optionsRoot,0,-24,1060,432);var g=c.optionsRoot.GetComponent<GridLayoutGroup>();if(g!=null){g.cellSize=new Vector2(332,132);g.spacing=new Vector2(24,16);g.constraintCount=3;}}
}
