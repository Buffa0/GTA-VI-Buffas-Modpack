using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Windows.Shapes;
using System.Reflection;
using System.Diagnostics;
using Forms=System.Windows.Forms;
using Path=System.IO.Path;

public class Buffa {
 public Window w; public bool english; public int page;
 public string game="",backup="";public Plan plan; public bool busy,finished;
 public bool[] flags=Enumerable.Repeat(true,19).ToArray();
 bool copied,contractor;
 T UI<T>(string name)where T:FrameworkElement{return (T)w.FindName(name);}
 string L(string sv,string en){return english?en:sv;}
 static Brush C(string s){return (Brush)new BrushConverter().ConvertFromString(s);}
 StackPanel body; Button next,back,detail;
 const string mint="#65EDDA",dim="#B8C2DC",navy="#202B47";
 static Stream Resource(string n){return Assembly.GetExecutingAssembly().GetManifestResourceStream(n);}
 static BitmapImage Art(string n){
 var i=new BitmapImage();using(var f=Resource(n)){i.BeginInit();i.CacheOption=BitmapCacheOption.OnLoad;i.StreamSource=f;i.EndInit();}i.Freeze();return i;
 }
 const string release="1.1.5";
 const string releases="https://github.com/Buffa0/GTA-VI-Buffas-Modpack/releases/latest";
 string status="wait";
 public static bool Newer(string tag){
 Version v;return Version.TryParse(tag.Trim().TrimStart('v'),out v)&&v>new Version(release);
 }
 static string Latest(){
 var gh=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"GitHub CLI","gh.exe");
 if(!File.Exists(gh))return "missing";
 try{
 var psi=new ProcessStartInfo(gh,"release view --repo github.com/Buffa0/GTA-VI-Buffas-Modpack --json tagName --jq .tagName"){CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true};
 psi.EnvironmentVariables["GH_PROMPT_DISABLED"]="1";
 using(var p=Process.Start(psi)){
 p.BeginErrorReadLine();
 if(!p.WaitForExit(10000)){p.Kill();return "offline";}
 if(p.ExitCode!=0)return "offline";
 string tag=p.StandardOutput.ReadToEnd().Trim();Version v;
 if(!Version.TryParse(tag.TrimStart('v'),out v))return "offline";
 return Newer(tag)?"new":"ok";
 }
 }catch{return "offline";}
 }
 void UpdateLabel(){
 var b=UI<Button>("updates");
 b.Content=status=="new"?L("Ny version ↗","Update ↗"):"v"+release+"  ·  GitHub";
 b.ToolTip=status=="ok"?L("Senaste versionen","Up to date"):status=="new"?L("Hämta ny version","Download update"):status=="missing"?L("Automatisk kontroll kräver inloggad GitHub CLI","Automatic checks require signed-in GitHub CLI"):status=="wait"?L("Kontrollerar…","Checking…"):L("Kunde inte kontrollera. Öppna GitHub manuellt.","Check unavailable. Open GitHub manually.");
 }
 public Buffa(){
 english=CultureInfo.CurrentUICulture.TwoLetterISOLanguageName!="sv";
 using(var f=Resource("App.xaml"))w=(Window)XamlReader.Load(f);
 w.Width=Math.Min(1100,SystemParameters.WorkArea.Width*.97);w.Height=Math.Min(754,SystemParameters.WorkArea.Height*.97);
 w.MinWidth=Math.Min(800,w.Width);w.MinHeight=Math.Min(560,w.Height);
 UI<Image>("stitch").Source=Art("Stitch.png");UI<Image>("logo").Source=Art("Logo.png");
 body=UI<StackPanel>("content");next=UI<Button>("next");back=UI<Button>("back");detail=UI<Button>("detail");
 w.Loaded+=async(o,e)=>{status=await Task.Run(()=>Latest());UpdateLabel();};
 UI<Button>("updates").Click+=(o,e)=>{try{Process.Start(new ProcessStartInfo(releases){UseShellExecute=true});}catch{MessageBox.Show(releases);}};
 UI<Button>("keys").Click+=(o,e)=>Popup(L("Kortkommandon","Key bindings"),L(
 "Buffas förval · förutsätter att respektive ändring har installerats\n\nF12                Körvy (RB för körläge av)\nM / RS + ←     EatMe · ät (Shift + M kastar)\nF3                  Evail · fordonsmeny\n1–7                Helljus, varningsblinkers, fönster, baklucka,\n                       motorhuv, lås och motor\nF2                  Perpetuity\nRS + LB          Perpetuity · tryck in höger spak och håll LB\nLS + ↓            The Contractor · vänster spak och styrkors ned\n\nVodka Continued 1.1.4 · kan variera med egen profil\n\nF8                  Växla kameracentrering i fordon\nF11                Prestandavarningar\n\nKerosene · genvägen för förstaperson stängs av.\nNative First Person behåller sina egna kontroller.",
 "Buffa defaults · requires the corresponding changes to be installed\n\nF12                Driving HUD (RB mode switch off)\nM / RS + ←     EatMe · eat (Shift + M discards)\nF3                  Evail · vehicle menu\n1–7                High beams, hazards, windows, trunk,\n                       hood, locks and engine\nF2                  Perpetuity\nRS + LB          Perpetuity · right stick click and LB\nLS + ↓            The Contractor · left stick click and D-pad down\n\nVodka Continued 1.1.4 · custom profiles may differ\n\nF8                  Cycle vehicle camera auto-center\nF11                Performance alerts\n\nKerosene · first-person shortcut disabled.\nNative First Person keeps its own controls."));
 UI<Button>("sv").Click+=(o,e)=>{english=false;Draw();};UI<Button>("en").Click+=(o,e)=>{english=true;Draw();};
 next.Click+=async(o,e)=>{try{if(finished){w.Close();return;}if(page==0){page++;Draw();}else if(page==1){await Work(false);}else if(page==2){plan.Build(flags);page++;Draw();}else if(plan.pending.Count==0){finished=true;Draw();}else if(MessageBox.Show(w,L("Godkänn ändringarna i ","Apply the changes in ")+game+"?\n"+L("En säkerhetskopia skapas först.","A backup will be created first."),"GTA VI · Buffa’s Modpack",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes)await Work(true);}catch(Exception ex){Error(ex);}};
 back.Click+=(o,e)=>{if(finished){OpenFolder();return;}if(page==0)Mods();else{page=page==3?1:page-1;plan=null;Draw();}};
 detail.Click+=(o,e)=>{if(page==0)OpenWeb();else if(page==1)Mods();else Report();};
 w.Closing+=(o,e)=>{e.Cancel=busy;};Draw();
 }
 void OpenFolder(){try{if(Directory.Exists(backup))Process.Start("explorer.exe","\""+backup+"\"");}catch(Exception e){Error(e);}}
 void OpenWeb(){try{Process.Start(new ProcessStartInfo("https://aviary.at/"){UseShellExecute=true});}catch(Exception e){Error(e);}}
 TextBlock T(string s,int size=16,string col=dim,bool bold=false){return new TextBlock{Text=s,Foreground=C(col),FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap,LineHeight=size*1.38,VerticalAlignment=VerticalAlignment.Center};}
 void Line(string s,int gap=10,int size=16,string color=dim,bool bold=false){var t=T(s,size,color,bold);t.Margin=new Thickness(0,0,6,gap);body.Children.Add(t);}
 Border Box(UIElement child,bool warn=false){var b=new Border{Background=C(warn?"#332A2C":"#1E2945"),CornerRadius=new CornerRadius(14),BorderThickness=new Thickness(1),BorderBrush=C(warn?"#684F43":"#344463"),Padding=new Thickness(18,14,18,14),Margin=new Thickness(0,4,5,14),Child=child};body.Children.Add(b);return b;}
 void Note(string s){Box(T(s,14,"#FFDAA5"),true);}
 Button B(string s,RoutedEventHandler h){var b=new Button{Content=s,VerticalAlignment=VerticalAlignment.Center};b.Click+=h;return b;}
 void Popup(string title,string text){
 var dialog=new Window{Owner=w,Width=Math.Min(740,w.ActualWidth),Height=Math.Min(580,w.ActualHeight),Title=title,Background=C("#11172C"),WindowStartupLocation=WindowStartupLocation.CenterOwner};
 dialog.Content=new TextBox{Text=text,IsReadOnly=true,Background=C("#11172C"),Foreground=C("#EBF1FF"),BorderThickness=new Thickness(0),Padding=new Thickness(23),TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,FontFamily=new FontFamily("Segoe UI"),FontSize=16};dialog.ShowDialog();
 }
 void Mods(){try{Popup(L("Buffas favoriter  /  Alla moddar","Buffa’s picks  /  All mods"),L(
 "BUFFAS FAVORITER\n\nHomestead   ·   Köp och möblera hem. Parkera vid huset.\nDriving Overhaul   ·   Anpassa växling, grepp och stabilitet.\nEatMe   ·   Beställ mat i mobilen och fyll kylen.\nHeavy Weight   ·   Följ hur kroppsvikten förändras över tid.\nThe Contractor   ·   Ta uppdrag via telefonen.\nBank Heist   ·   Klipp larmet och borra upp valvet som Lucia.\nPerpetuity   ·   Ta över baser och försvara ditt område.\n\nSEPARAT INSTALLATION\nLeonida Outfitters   ·   Kläder, frisör och tatueringar via egen installer.\n\nALLA 55 POSTER I aVIary\n\n",
 "BUFFA’S PICKS\n\nHomestead   ·   Buy and furnish homes. Park your cars outside.\nDriving Overhaul   ·   Tune shifts, traction and stability.\nEatMe   ·   Order meals by phone and stock your fridge.\nHeavy Weight   ·   Watch body weight change over time.\nThe Contractor   ·   Take contracts by phone.\nBank Heist   ·   Cut the alarm and drill the vault as Lucia.\nPerpetuity   ·   Capture bases and defend your turf.\n\nSEPARATE INSTALLATION\nLeonida Outfitters   ·   Clothes, hair and tattoos via its own installer.\n\nALL 55 aVIary ENTRIES\n\n")+File.ReadAllText(Plan.dir+"Modlista.txt"));}catch(Exception e){Error(e);}}
 void Report(){
 string heading=L("Kontroll före ändringar","Pre-installation check");
 var rows=new List<string>{heading,game,"",summary(),hooks(),"",L("aVIarys filvarningar","aVIary file warnings"),why(),"",L("Jämförelse och planerade ändringar","Comparison and planned changes")};
 rows.AddRange(plan.messages.Select(Translate));
 if(backup!=""){rows.Add("");rows.Add("Backup   "+backup);}
 Popup(L("Kontrollrapport","Check report"),string.Join("\r\n",rows));
 }
 string LeoStatus(){
  string s=plan.leo=="ok"?L("klädpaket verifierat","clothing pack verified")+" ("+plan.leoFiles+")"+plan.leoEdition:
   plan.leo=="missing"?L("saknas","not found"):plan.leo=="partial"?L("filer saknas","files missing"):
   plan.leo=="path"?L("annan spelmapp","different game folder"):plan.leo=="different"?L("ändrade paketfiler","changed pack files"):L("kan inte verifieras","could not verify");
  return "Leonida Outfitters   ·   "+s;
 }
 void OutfittersPanel(){
  Line(LeoStatus(),6,16,plan.leo=="ok"?mint:"#FFD194",true);
  if(plan.leo=="ok")return;
  Line(L("Valfri separat installation. Du kan fortsätta utan den.","Optional separate installation. You can continue without it."),5,14);
  var row=new StackPanel{Orientation=Orientation.Horizontal};
  var help=B(L("Installationshjälp","Setup guide"),(o,e)=>Popup("Leonida Outfitters",LeoStatus()+"\n\n"+L(
   "1. Stäng spelet. Låt den här guiden vara öppen.\n\n2. Öppna aVIary och välj samma Vodka-installation som här.\n\n3. Sök efter Leonida Outfitters. Välj Install om den saknas. Om den redan finns, kontrollera först vald spelmapp och version. Kör vid behov om moddens eget installationsprogram. Ha cirka 3 GB ledigt.\n\n4. Välj Immersive för att handla i butiker som i Buffas spel. Välj menyvarianten om du vill ha Wardrobe Studio i pausmenyn. Vänta tills installationen är klar.\n\n5. Stäng aVIary och välj Kontrollera igen här. Om kontrollen inte lyckas, granska spelmappen och installationsloggen. Guiden ändrar inga Leo-filer.",
   "1. Close the game. Keep this wizard open.\n\n2. Open aVIary and select the same Vodka installation as here.\n\n3. Search for Leonida Outfitters. Choose Install if missing. If already installed, check the game folder and version first. Rerun its installer if necessary. Allow about 3 GB free.\n\n4. Choose Immersive for in-store shopping like Buffa, or the menu edition for Wardrobe Studio in the pause menu. Wait for setup to finish.\n\n5. Close aVIary and click Check again here. If verification fails, check the game directory and setup log. The wizard leaves Outfitters files untouched.")+"\n\n"+game));
  row.Children.Add(help);
  var again=B(L("Kontrollera igen","Check again"),async(o,e)=>{try{await Work(false);}catch(Exception ex){Error(ex);}});
  again.Margin=new Thickness(10,0,0,0);row.Children.Add(again);
  body.Children.Add(row);
 }
 string summary(){return L("Matchar ","Matched ")+plan.okCount+" / "+plan.reference.Count+L("     Saknas ","     Missing ")+plan.missing+L("     Avviker ","     Different ")+plan.changed+L("     Extra ","     Extra ")+plan.extras;}
 string hooks(){return LeoStatus()+"\nPandaMart   "+(plan.pandaMissing==0?L("alla filer finns","all files present"):plan.pandaMissing+L(" filer saknas"," missing files"))+"\nVISE + ViceHook.dll   "+Match(plan.rootHook)+"\nmods\\ViceHook.dll   "+Match(plan.hook);}
 string Match(bool ok){return ok?L("matchar","match"):L("kontrollera version och placering","check version and location");}
 string why(){return L("EatMe får nya knappar. Heavy Weight flyttas till plugins om rätt version finns i mods. Perpetuity får ändrade kontroller och notiser. The Contractor får ändrade kontroller och förklädnader avstängda. aVIary kan därför visa saknade eller ändrade filer. Repair kan ångra dessa val. Granska andra varningar separat.","EatMe gets new controls. Heavy Weight moves to plugins if the expected version is in mods. Perpetuity gets custom controls and notices. The Contractor gets custom controls and disables disguises. aVIary may flag missing or changed files. Repair can undo these choices. Review other warnings separately.");}
 void Error(Exception e){busy=false;MessageBox.Show(w,Translate(e.Message),"GTA VI · Buffa’s Modpack",MessageBoxButton.OK,MessageBoxImage.Warning);if(page>0&&!finished){page=1;plan=null;}Draw();}
 async Task Work(bool apply){
 busy=true;Draw(); var bar=new ProgressBar{Minimum=0,Maximum=100,Height=10,Background=C(navy),Foreground=C(mint),BorderThickness=new Thickness(0)};
 var label=T("0 %",18,mint,true);label.Margin=new Thickness(0,15,0,0);body.Children.Add(bar);body.Children.Add(label);
 var reporter=new Progress<int>(v=>{bar.Value=v;label.Text=v+" %";});
 Action<int> progress=n=>((IProgress<int>)reporter).Report(n);
 if(apply){plan.progress=progress;backup=await Task.Run(()=>plan.Apply());finished=true;}
 else{plan=await Task.Run(()=>{var p=new Plan(game);p.contractor=contractor;p.progress=progress;p.Compare();return p;});page=2;}
 busy=false;Draw();
 }
 public void Draw(){
 body.Children.Clear();UI<ScrollViewer>("scroller").ScrollToHome();
 var nav=UI<UniformGrid>("nav");nav.Children.Clear();
 var stages=L("Import|Spelmapp|Kontroll|Godkänn","Import|Game folder|Check|Approve").Split('|');
 for(int i=0;i<4;i++){var p=new StackPanel{Margin=new Thickness(0,0,8,0)};var c=i<=page?mint:"#3A4563";p.Children.Add(new Border{Height=4,Background=C(c),CornerRadius=new CornerRadius(2),Margin=new Thickness(0,0,0,9)});p.Children.Add(T((i<page||finished?"✓":(i+1).ToString())+"   "+stages[i],14,i<=page?mint:dim,true));nav.Children.Add(p);}
 UpdateLabel();UI<Button>("keys").Content=L("Kortkommandon","Key bindings");UI<TextBlock>("langtitle").Text=L("Språk","Language");
 foreach(string lang in new[]{"sv","en"}){var b=UI<Button>(lang);bool active=(lang=="en")==english;b.Background=C(active?mint:navy);b.Foreground=C(active?"#102138":"White");b.IsEnabled=!busy;}
 UI<TextBlock>("step").Text=finished?L("SLUTRAPPORT","SUMMARY"):L("STEG 0","STEP 0")+(page+1)+"   /   04";
 UI<TextBlock>("title").Text=finished?L("Kontrollen är klar","Check complete"):busy?(page==1?L("Kontrollerar filer","Checking files"):L("Installerar och verifierar","Installing and verifying")):L("Importera i aVIary|Välj din spelmapp|Kontrollera dina val|Godkänn ändringarna","Import into aVIary|Select your game folder|Review your choices|Approve changes").Split('|')[page];
 back.Content=finished?L("Öppna backup","Open backup"):page==0?L("Favoriter & modlista","Picks & mod list"):page==3?L("Ny kontroll","Check again"):L("←  Tillbaka","←  Back");
 detail.Content=page==0?L("Hämta aVIary  ↗","Get aVIary  ↗"):page==1?L("Modlista","Mod list"):L("Detaljer","Details");
 next.Content=finished?L("Stäng","Close"):page==3&&plan.pending.Count==0?L("Visa resultat","View results"):L("Fortsätt  →|Kontrollera  →|Sammanfatta  →|Godkänn och installera","Continue  →|Check files  →|Review changes  →|Approve and install").Split('|')[page];
 next.IsEnabled=!busy&&(page!=1||game!="");back.IsEnabled=!busy&&(!finished||backup!="");detail.IsEnabled=!busy;
 if(busy){Line(page==1?L("Jämför dina filer och kontrollerar beroenden.","Comparing files and checking dependencies."):L("Säkerhetskopierar originalen, tillämpar valen och verifierar resultatet.","Backing up originals, applying changes and verifying the result."));return;}
 if(finished){
 Line("✓  "+plan.pending.Count+L(" filändringar verifierade"," file changes verified"),12,20,mint,true);
 if(backup!="")Box(T(L("Säkerhetskopia\n","Backup\n")+backup,15));
 Line(L("Kontroll före installationen","Before installation"),5,15,"White",true);Line(summary(),8,14);Line(hooks(),8,14);
 Line(L("Kontrollera avvikelser under Detaljer. Starta inte vid skyddsvarningar.","Review differences under Details. Do not launch if security alerts appear."),4,14);return;
 }
 if(page==0){
 Line(L("Kopiera Buffas lista. Slutför importen i aVIary och fortsätt sedan här.","Copy Buffa’s list. Finish importing in aVIary, then continue here."),15);
 var opt=new CheckBox{Content=L("Ta med The Contractor i aVIary (Defender-varning)","Include The Contractor in aVIary (Defender warning)"),IsChecked=contractor};opt.Click+=(o,e)=>{contractor=opt.IsChecked==true;copied=false;Draw();};body.Children.Add(opt);
 var row=new DockPanel();var btn=B(copied?L("✓ Kopierad","✓ Copied"):L("Kopiera kod","Copy code"),(o,e)=>{try{var code=Plan.Code(contractor);Clipboard.SetText(code);copied=true;Draw();}catch(Exception err){MessageBox.Show(Translate(err.Message)+"\nAVIARY-LIST.txt");}});
 DockPanel.SetDock(btn,Dock.Right);row.Children.Add(btn);var group=new StackPanel();group.Children.Add(T((contractor?"57":"56")+" aVIary + VISE 1.2.2",19,"White",true));group.Children.Add(T("AVIARY-LIST:eyJhdm…",14));row.Children.Add(group);Box(row);
 Line(L("1.   Öppna My mods → Import i aVIary.","1.   Open My mods → Import in aVIary."),6);
 Line(L("2.   Klistra in med Ctrl + V och granska listan.","2.   Paste with Ctrl + V and review the list."),6);
 Line(L("3.   Importera. Steg 3 kontrollerar Leonida Outfitters separat.\n4.   Stäng spelet, launchern och aVIary.","3.   Import. Step 3 checks Leonida Outfitters separately.\n4.   Close the game, launcher and aVIary."),13);
 Note(L("VISE 1.2.2 installeras här. Defender har flaggat Contractor Pay. Lämna valet av tills det är utrett. Återställ inga blockerade filer.","VISE 1.2.2 is bundled. Defender flagged Contractor Pay. Leave it unchecked pending review. Do not restore blocked files."));
 }else if(page==1){
 Line(L("Välj mappen med spelets startfil. Du kan också klistra in sökvägen.","Select the folder containing both files below, or paste its path."),14);
 Box(T("vodka-continued.exe",17,"White",true));
 var input=new TextBox{Text=game,FontSize=16,Padding=new Thickness(12),Background=C("#0D1325"),Foreground=C("White"),CaretBrush=C(mint),BorderBrush=C("#3B4865"),Margin=new Thickness(0,4,5,12)};
 input.TextChanged+=(o,e)=>{game=input.Text.Trim().Trim('"');next.IsEnabled=game.Length>0;};body.Children.Add(input);
 var pick=B(L("Bläddra…","Browse…"),(o,e)=>{using(var f=new Forms.FolderBrowserDialog{ShowNewFolderButton=false,Description=L("Välj din Continued-mapp","Select your Continued folder")}){if(f.ShowDialog()==Forms.DialogResult.OK)input.Text=f.SelectedPath;}});
 pick.HorizontalAlignment=HorizontalAlignment.Left;body.Children.Add(pick);
 Line("",0);Line(L("Kontrollen läser filer utan att ändra dem. Sparfiler och grafikinställningar lämnas orörda.","The check only reads files. Saves and graphics settings are left untouched."),6,15);
 }else if(page==2){
 Line(L("VISE 1.2.2 ingår. Befintliga filer säkerhetskopieras.","VISE 1.2.2 included. Existing files are backed up."),6,15,mint,true);OutfittersPanel();Line(summary(),6,14,mint,true);
 Line(L("Alla val är förvalda. Avmarkera det du vill hoppa över.","All options are selected. Uncheck any you want to skip."),4,15);
 var names=L("Heavy Weight · kontrollera och flytta till plugins vid behov|Heavy Weight · Stuffed Belly på, viktupplåsning på|Kerosene · tillägg på, ta bort Clean Rec, Ghost, Noclip och förstapersonstangenten|Evail · F3-menyn och fordonsknapparna 1–7|Native First Person · synfält 99°|VI Interiors · dölj husikoner, folk på, 80 % låst|VarIableWeather · på|The Contractor · stäng av förklädnader|No Witnesses · 0.3.5|The Contractor · liggande med LS + styrkors ned|Perpetuity · F2, RS + LB och flyttade notiser|Kroppar kan upptäckas|Övervakningskameror kan se brott|Korta notiser om vittnen och mobilanvändning|EatMe · M för att äta, Shift + M för att kasta|EatMe · RS + styrkors vänster för att äta|Driving Overhaul · HUD på F12, stäng av RB för körläge|Real Guns · skott och explosioner på 100 %|VISE · minst 4 096 textplatser i VISE","Heavy Weight · check and move to plugins if needed|Heavy Weight · Stuffed Belly on, weight unlock on|Kerosene · enable addons, clear Clean Rec, Ghost, Noclip and first-person keys|Evail · F3 menu and vehicle keys 1–7|Native First Person · 99° field of view|VI Interiors · hide house icons, people on, 80% locked|VarIableWeather · on|The Contractor · disable disguises|No Witnesses · 0.3.5|The Contractor · prone with LS + D-pad down|Perpetuity · F2, RS + LB and repositioned notices|Bodies can be discovered|Security cameras can detect crimes|Brief witness and phone notices|EatMe · M to eat, Shift + M to discard|EatMe · RS + D-pad left to eat|Driving Overhaul · HUD on F12, disable RB mode switch|Real Guns · shots and explosions at 100%|VISE · at least 4,096 VISE text slots").Split('|');
 var sub=new StackPanel{Margin=new Thickness(25,0,0,0),IsEnabled=flags[8]};foreach(int i in new[]{0,1,2,3,4,5,6,7,8,11,12,13,14,15,9,10,16,17,18}){if(!contractor&&(i==7||i==9))continue;int j=i;var box=new CheckBox{Content=names[j],IsChecked=flags[j]};box.Click+=(o,e)=>{flags[j]=box.IsChecked==true;if(j==8)sub.IsEnabled=flags[8];};(j>=11&&j<=13?sub:body).Children.Add(box);if(j==8)body.Children.Add(sub);}
 }else{
 Line(plan.pending.Count+L(" planerade filändringar"," planned file changes"),7,19,mint,true);
 Line(hooks(),8,15);
 Note(L("Varför varnar aVIary?\n","Why might aVIary warn me?\n")+why());
 Line(L("Öppna Detaljer för att granska sökvägar och val som hoppas över. En säkerhetskopia skapas innan några filer ändras.","Open Details to review paths and skipped options. A backup is created before files change."),5,15);
 }
 }
 public string Translate(string s){
 if(!english)return s;
 var pairs=new[]{"Fel format|Invalid format","Kontrollera importlistan|Check the import list","Välj spelmappen.|Select your game folder.","Välj mappen med vodka-continued.exe och vise_core.dll.|Select the folder with vodka-continued.exe and vise_core.dll.","Fel sökväg|Invalid path","Länkad sökväg|Linked path","Saknas, hoppas över|Missing, skipped","Saknas eller annan version|Missing or different version","Saknas    |Missing    ","Avviker    |Different    ","Filen ändrades under kontrollen.|File changed during the scan.","Flytta från|Move from","Lägg till|Add","Ändra    |Change    ","Ingen entydig rad|No unique match for","Heavy Weight kräver Kerosene i plugins.|Heavy Weight needs Kerosene in plugins.","Två HeavyWeight.asi. Kontrollera i aVIary.|Two HeavyWeight.asi files. Check aVIary.","Heavy Weight saknas.|Heavy Weight is missing.","Ofullständiga resurser. Kontrollera Heavy Weight i aVIary.|Incomplete resources. Check Heavy Weight in aVIary.","Annan Heavy Weight-version. Flytt hoppas över.|Different Heavy Weight version. Move skipped.","Fel kontrollsumma|Checksum mismatch","Inga ändringar valda.|No changes selected.","Stäng spelet först.|Close the game first.","Backupmappen finns redan.|Backup folder already exists.","Kontrollera igen. Filen ändrades|Run the check again. File changed","Fel i säkerhetskopia|Backup error","Ändrad fil|Changed file","Verifieringsfel|Verification failed","Ändringar återställda.|Changes rolled back.","Kontrollera |Check "};
 foreach(var pair in pairs){var z=pair.Split('|');s=s.Replace(z[0],z[1]);}return s;
 }
 [STAThread] public static void Main(){
 try{var app=new Application();var ui=new Buffa();app.Run(ui.w);}
 catch(Exception e){MessageBox.Show(e.Message,"GTA VI · Buffa’s Modpack");}
 }
}
