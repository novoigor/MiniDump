using System.Collections.Generic;
using UnityEngine;

namespace MiniDump
{
    [DisallowMultipleComponent]
    public sealed class MiniDumpGame : MonoBehaviour
    {
        sealed class Debris
        {
            public int Kind;
            public Transform View;
            public Vector2 Home;
            public float Flight;
            public bool Flying;
        }

        static readonly Vector2 DockPos = new Vector2(-9.8f,-2.55f);
        const float MapHalfW = 11.6f, MapHalfH = 5.35f;
        readonly List<Rect> blocks = new List<Rect>();
        readonly List<Debris> debris = new List<Debris>();
        CleanupRules rules;
        MiniDumpArt art;
        Transform level, robot, halo;
        Camera view;
        AudioSource sfx;
        AudioClip pickSound, bankSound, upgradeSound, clearSound;
        Font font;
        GUIStyle button, center, left;
        bool started, paused, zoneClear, closeDock, shopOpen;
        bool muted;
        float heading, noticeUntil, playTime;
        string notice = "";
        Vector2 velocity;
        int hoverKind = -1;
        static Color C(uint v,float a=1) => MiniDumpArt.Hex(v,a);

        void Awake()
        {
            Application.targetFrameRate = 60;
            art = new MiniDumpArt();
            rules = new CleanupRules();
            font = Resources.Load<Font>("DejaVuSans");
            if (!font) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var cameraObject = new GameObject("Камера");
            cameraObject.transform.SetParent(transform,false);
            cameraObject.transform.position = new Vector3(0,0,-12);
            view = cameraObject.AddComponent<Camera>();
            view.orthographic = true;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = C(0x10232b);
            cameraObject.AddComponent<AudioListener>();
            sfx = gameObject.AddComponent<AudioSource>(); sfx.playOnAwake = false; sfx.spatialBlend = 0;
            pickSound = art.Tone("Сбор",540,970,.11f);
            bankSound = art.Tone("Разгрузка",370,890,.24f);
            upgradeSound = art.Tone("Апгрейд",450,1160,.34f);
            clearSound = art.Tone("Чистая зона",540,1340,.48f);
            MakeStage();
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-miniDumpSmoke") >= 0)
                Smoke();
        }

        void MakeStage()
        {
            if (level != null) { level.gameObject.SetActive(false); Destroy(level.gameObject); }
            debris.Clear(); blocks.Clear(); zoneClear = false; hoverKind = -1; paused = false; shopOpen = false;
            velocity = Vector2.zero; heading = -90; notice = ""; noticeUntil = 0;
            level = MiniDumpArt.Node(CleanupRules.Names[rules.Stage],transform,Vector2.zero);
            PaintMap();
            art.Dock(MiniDumpArt.Node("Станция переработки",level,DockPos));
            halo = art.Shape(level,"Рабочий радиус",0,0,1,1,C(0x9eeaba,.56f),18,3).transform;
            robot = art.Robot(level);
            robot.position = DockPos + new Vector2(1.70f,.12f);
            robot.rotation = Quaternion.Euler(0,0,heading);
            closeDock = true;
            PlaceDebris();
        }

        void PaintMap()
        {
            int stage=rules.Stage;
            uint surface=stage==0?0x305250U:stage==1?0x435361U:0x57534dU;
            uint rim=stage==0?0x426e5fU:stage==1?0x677a82U:0x875e4dU;
            art.Shape(level,"Тень участка",0,-.10f,23.9f,10.95f,C(0x091b25,.74f),-10);
            art.Shape(level,"Бордюр",0,0,23.55f,10.85f,C(rim),-9);
            art.Shape(level,"Покрытие",0,0,23.1f,10.48f,C(surface),-8);
            for (float x=-11;x<=11;x+=1.1f)
                art.Line(level,new Vector2(x,-5.12f),new Vector2(x,5.12f),.021f,C(0x9dc1af,.13f),-7);
            for (float y=-4.9f;y<=5;y+=1.12f)
                art.Line(level,new Vector2(-11.45f,y),new Vector2(11.45f,y),.021f,C(0x9dc1af,.13f),-7);
            var rng = new System.Random(140+stage);
            for (int i=0;i<120;i++)
            {
                float x=(float)rng.NextDouble()*22.6f-11.3f;
                float y=(float)rng.NextDouble()*10.1f-5.05f;
                art.Shape(level,"Фактура",x,y,.04f+(float)rng.NextDouble()*.1f,.036f,C(0xccd0a6,.20f),-6,2);
            }
            if(stage==0)
            {
                Island(-4.05f,2.24f,3.8f,1.3f,0x597859); Island(2.6f,-1.7f,3.3f,1.55f,0x597859);
                Island(7.7f,2.95f,3.4f,1.28f,0x597859);
                Tree(-5.4f,2.3f); Tree(-3.2f,2.48f); Tree(1.65f,-1.6f);
                Tree(3.43f,-1.64f); Tree(7.19f,3.03f); Tree(8.7f,2.93f);
            }
            else if(stage==1)
            {
                for(int i=0;i<10;i++)
                {
                    float x=-10.2f+i*2.15f;
                    art.Line(level,new Vector2(x,2.84f),new Vector2(x,4.85f),.068f,C(0xb9c7cb,.60f),-4);
                    art.Line(level,new Vector2(x,-4.75f),new Vector2(x,-3.56f),.068f,C(0xb9c7cb,.48f),-4);
                }
                Car(-5.7f,3.75f,0xd99076); Car(-1.45f,3.78f,0x68adab); Car(5.05f,3.75f,0xe5ae65);
                Car(9.4f,3.75f,0x7093bf); Car(1.65f,-3.77f,0xe5ae65); Car(8.0f,-3.76f,0xd99076);
                Island(.8f,.3f,4.28f,.54f,0x6a8378);
            }
            else
            {
                Pallet(-5.4f,2.65f,3.6f,1.3f); Pallet(2.6f,2.55f,3.6f,1.3f);
                Pallet(7.65f,-2.5f,4f,1.22f); Pallet(-1.85f,-2.85f,3.03f,1.2f);
                for(int i=0;i<13;i++)
                {
                    float x=-7.6f+i*1.35f;
                    art.Line(level,new Vector2(x,4.57f),new Vector2(x+.52f,4.86f),.075f,C(0xe4b858,.65f),-4);
                }
            }
        }

        void Island(float x,float y,float w,float h,uint color)
        {
            Block(x,y,w,h);
            art.Shape(level,"Тень ограды",x+.09f,y-.12f,w+.12f,h+.1f,C(0x172b32,.47f),3,2);
            art.Shape(level,"Борт ограды",x,y,w,h,C(0x233d42),4,2);
            art.Shape(level,"Насыпь",x,y+.03f,w-.12f,h-.10f,C(color),5,2);
        }

        void Tree(float x,float y)
        {
            art.Shape(level,"Тень кроны",x+.13f,y-.11f,1.35f,1.05f,C(0x102c2b,.48f),6,1);
            art.Shape(level,"Крона",x,y,1.22f,1.16f,C(0x408356),7,1);
            art.Shape(level,"Свет кроны",x-.13f,y+.08f,.82f,.72f,C(0x74a766),8,1);
            art.Shape(level,"Свет кроны",x+.25f,y+.2f,.34f,.33f,C(0x91bb6a),8,1);
        }

        void Car(float x,float y,uint color)
        {
            Block(x,y,1.32f,1.9f);
            art.Shape(level,"Тень машины",x+.09f,y-.10f,1.49f,2.02f,C(0x1b2c3c,.52f),3,2);
            art.Shape(level,"Кузов",x,y,1.31f,1.90f,C(color),4,2);
            art.Shape(level,"Стёкла",x,y+.11f,1.03f,1.24f,C(0x304854),5,2);
            art.Shape(level,"Крыша",x,y+.04f,.93f,.73f,C(color),6,2);
            art.Shape(level,"Фары",x,y+.80f,.76f,.075f,C(0xffe6a1),6,2);
        }

        void Pallet(float x,float y,float w,float h)
        {
            Island(x,y,w,h,0x86614d);
            for(int i=0;i<7;i++)
                art.Shape(level,"Доска палеты",x+(i-3)*w/7.6f,y,w/9f,h*.77f,C(i%2==0?0xa57b54U:0x9a6c50U),6,2);
            art.Shape(level,"Стропа",x-.69f,y,.09f,h*.93f,C(0xf1ba61),7);
            art.Shape(level,"Стропа",x+.69f,y,.09f,h*.93f,C(0xf1ba61),7);
        }

        void Block(float x,float y,float w,float h) => blocks.Add(new Rect(x-w/2,y-h/2,w,h));

        bool NearObstacle(Vector2 p,float m)
        {
            foreach(var r in blocks)
                if (p.x > r.xMin-m && p.x < r.xMax+m && p.y > r.yMin-m && p.y < r.yMax+m) return true;
            return false;
        }

        void PlaceDebris()
        {
            var rng=new System.Random(6003+rules.Stage*103);
            var spots=new List<Vector2>();
            for(int y=0;y<10;y++) for(int x=0;x<22;x++)
            {
                var cell=new Vector2(-10.52f+x*.998f,-4.58f+y*1.00f);
                cell += new Vector2((float)(rng.NextDouble()-.5)*.24f,(float)(rng.NextDouble()-.5)*.22f);
                if (!NearObstacle(cell,.54f) && (cell-DockPos).sqrMagnitude > 6.7f) spots.Add(cell);
            }
            for(int i=spots.Count-1;i>0;i--)
            {
                int j=rng.Next(i+1); var q=spots[i]; spots[i]=spots[j]; spots[j]=q;
            }
            int slot=0;
            for(int k=0;k<CleanupRules.Items.Length;k++)
                for(int n=0;n<CleanupRules.Counts[rules.Stage][k];n++)
                {
                    var p=spots[slot++];
                    debris.Add(new Debris{Kind=k,Home=p,View=art.Trash(level,p,k,rng.Next(-30,31))});
                }
        }

        void Update()
        {
            view.orthographicSize = Mathf.Max(7.45f, 13.1f / view.aspect);
            if (!started)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) StartGame();
                return;
            }
            if (zoneClear)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) NextOrRestart();
                return;
            }
            if (shopOpen)
            {
                if(Input.GetKeyDown(KeyCode.F)||Input.GetKeyDown(KeyCode.Escape)) { shopOpen=false; return; }
                if(Input.GetKeyDown(KeyCode.Alpha1)||Input.GetKeyDown(KeyCode.Keypad1)) Upgrade(true);
                if(Input.GetKeyDown(KeyCode.Alpha2)||Input.GetKeyDown(KeyCode.Keypad2)) Upgrade(false);
                return;
            }
            if (!paused && closeDock && Input.GetKeyDown(KeyCode.F)) { OpenWorkshop(); return; }
            if (Input.GetKeyDown(KeyCode.Escape)) paused=!paused;
            if (paused) return;

            float dt=Mathf.Min(Time.deltaTime,.05f);
            playTime+=dt;
            float x=(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-
                    (Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0);
            float y=(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0)-
                    (Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0);
            Vector2 direction = new Vector2(x,y).normalized;
            velocity=Vector2.MoveTowards(velocity,direction*4.48f, dt*(direction==Vector2.zero?24:19));
            if (direction.sqrMagnitude>.001f)
                heading=Mathf.MoveTowardsAngle(heading,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg-90,900*dt);
            robot.rotation=Quaternion.Euler(0,0,heading);
            Vector2 point=robot.position;
            Vector2 nx=new Vector2(Mathf.Clamp(point.x+velocity.x*dt,-MapHalfW+.46f,MapHalfW-.46f),point.y);
            if(!NearObstacle(nx,.34f)) point=nx;
            Vector2 ny=new Vector2(point.x,Mathf.Clamp(point.y+velocity.y*dt,-MapHalfH+.46f,MapHalfH-.46f));
            if(!NearObstacle(ny,.34f)) point=ny;
            robot.position=point;
            float pulse=.025f*Mathf.Sin(Time.time*6);
            halo.position=point;
            halo.localScale=new Vector3(rules.Radius*2+pulse,rules.Radius*2+pulse,1);
            halo.rotation=Quaternion.Euler(0,0,Time.time*12);
            closeDock=(point-DockPos).sqrMagnitude < 3.70f;
            UpdateTrash(point,dt);
            if(Input.GetKeyDown(KeyCode.E)) Unload();
        }

        void UpdateTrash(Vector2 point,float dt)
        {
            hoverKind=-1;
            float best=rules.Radius*rules.Radius;
            bool cue=false;
            for(int i=debris.Count-1;i>=0;i--)
            {
                var item=debris[i];
                if(item.Flying)
                {
                    item.Flight+=dt*3.1f;
                    float progress=Mathf.Clamp01(item.Flight);
                    item.View.position=Vector2.Lerp(item.Home,point,progress*progress);
                    item.View.localScale=Vector3.one*Mathf.Lerp(1,.13f,progress);
                    item.View.Rotate(0,0,dt*450);
                    if(progress>=1) { Destroy(item.View.gameObject); debris.RemoveAt(i); }
                    continue;
                }
                float range=(item.Home-point).sqrMagnitude;
                if(range>rules.Radius*rules.Radius) continue;
                if(rules.TryCollect(item.Kind)) { item.Flying=true; cue=true; }
                else if (range<best) { best=range; hoverKind=item.Kind; }
            }
            if(cue) Play(pickSound,.80f);
        }

        void StartGame() { started=true; Notify("Собери мусор и вернись к станции",3); }
        void Notify(string msg,float sec=2.2f) { notice=msg; noticeUntil=Time.unscaledTime+sec; }

        void Play(AudioClip clip,float volume=1)
        {
            if (muted) return;
            sfx.pitch = clip == pickSound ? 1f + rules.Load*.015f : 1f;
            sfx.PlayOneShot(clip,volume);
        }

        void Unload()
        {
            if (!closeDock) { Notify("Подъедь к зелёной станции, чтобы разгрузиться"); return; }
            int received=rules.Unload();
            if(received==0) { Notify("Бак уже пуст"); return; }
            Notify("Переработано  •  +" + received + " кредитов");
            Play(bankSound);
            if(!rules.Clear) return;
            zoneClear=true; Play(clearSound);
            Debug.LogFormat("MINI_DUMP STAGE_CLEAR stage={0} trash={1} delivered={2} seconds={3:F1}",
                rules.Stage+1,rules.Total,rules.DeliveredValue,playTime);
            if(rules.Final) Debug.Log("MINI_DUMP GAME_COMPLETE");
        }

        void OpenWorkshop()
        {
            if(!closeDock || paused || zoneClear) return;
            shopOpen=true;
            velocity=Vector2.zero;
            noticeUntil=0;
        }

        void Upgrade(bool traction)
        {
            if(!closeDock) { Notify("Улучшения доступны рядом со станцией"); return; }
            int cost=traction?rules.PullCost:rules.TankCost;
            if(cost==0) { Notify("Достигнут максимальный уровень"); return; }
            if(!rules.TryUpgrade(traction)) { Notify("Не хватает кредитов: нужно " + cost); return; }
            Notify(traction?"Тяга увеличена. Новый мусор доступен!":"Бак увеличен. Меньше поездок к станции!");
            Play(upgradeSound);
        }

        void NextOrRestart()
        {
            if (rules.Final) { rules=new CleanupRules(); playTime=0; }
            else if (!rules.TryNext()) return;
            MakeStage();
            Notify(rules.Stage==0?"Новая уборка":"Зона открыта: " + CleanupRules.Names[rules.Stage],3);
        }

        void SetupGui()
        {
            if (left != null) return;
            left=new GUIStyle(GUI.skin.label) { font=font, alignment=TextAnchor.MiddleLeft, richText=false };
            center = new GUIStyle(left) { alignment=TextAnchor.MiddleCenter };
            button = new GUIStyle(GUI.skin.button) { font=font, fontSize=15, fontStyle=FontStyle.Bold };
        }

        void Box(float x,float y,float w,float h,Color c)
        {
            Color old=GUI.color; GUI.color=c; GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture); GUI.color=old;
        }

        void Text(float x,float y,float w,float h,string txt,int size,Color c,bool centered=false,bool bold=false)
        {
            GUIStyle s=centered?center:left; s.fontSize=size;s.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;s.normal.textColor=c;
            GUI.Label(new Rect(x,y,w,h),txt,s);
        }

        bool KeyButton(Rect r,string content,bool accent=false,bool enabled=true)
        {
            var old=GUI.color;
            bool was=GUI.enabled; GUI.enabled=was&&enabled;
            GUI.color=accent?C(0x9fe0ae):C(0xd0dfd9);
            bool pressed=GUI.Button(r,content,button);
            GUI.enabled=was; GUI.color=old;
            return pressed;
        }

        void OnGUI()
        {
            if(rules==null) return;
            SetupGui();
            Matrix4x4 old=GUI.matrix;
            const float vw=1400,vh=800;
            float factor=Mathf.Min(Screen.width/vw,Screen.height/vh);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-vw*factor)/2,(Screen.height-vh*factor)/2,0),Quaternion.identity,new Vector3(factor,factor,1));
            if(started)
            {
                bool guiWas = GUI.enabled; GUI.enabled = guiWas && !paused && !zoneClear && !shopOpen;
                Hud();
                GUI.enabled = guiWas;
            }
            if(!started) Overlay("МИНИ-СВАЛКА",null,
                "Подъезжай к мусору, чтобы втянуть его автоматически.","WASD / стрелки — движение  •  E — разгрузка у станции","Начать уборку  [Enter]",StartGame);
            else if(shopOpen) Workshop();
            else if(paused) Overlay("ПАУЗА","Робот подождёт.","Никаких таймеров и штрафов.","Esc — продолжить",
                "Продолжить",()=>paused=false);
            else if(zoneClear)
                Overlay(rules.Final?"ВСЁ ЧИСТО":"ЗОНА ЧИСТА",
                    rules.Final?"Все три площадки приведены в порядок.":CleanupRules.Names[rules.Stage]+" больше не захламлён.",
                    "Переработано в этой зоне: " + rules.Total + " предметов.",
                    "Всего заработано: " + rules.DeliveredValue + " кредитов",
                    rules.Final?"Играть снова  [Enter]":"Следующая площадка  [Enter]",NextOrRestart);
            GUI.matrix=old;
        }

        void Hud()
        {
            Box(24,18,1352,83,C(0x142932,.96f));
            Box(24,18,1352,3,C(0x69d7ae));
            Text(47,24,370,38,"МИНИ-СВАЛКА",27,C(0xf1f0ce),bold:true);
            Text(49,62,420,21,"ЗОНА 0"+(rules.Stage+1)+" / 03   •   " + CleanupRules.Names[rules.Stage],16,C(0xa6c9bf));
            Text(498,30,270,24,"УБОРКА   "+rules.Collected+" / "+rules.Total,16,C(0xdef4d1),bold:true);
            Box(498,61,296,10,C(0x38504f));
            Box(498,61,296*(float)rules.Collected/rules.Total,10,C(0x7ad4a0));
            Text(838,30,212,24,"БАК   "+rules.Load+" / "+rules.Capacity,16,C(0xdef4d1),bold:true);
            Box(838,61,179,10,C(0x38504f));
            Box(838,61,179*(float)rules.Load/rules.Capacity,10,rules.Load==rules.Capacity?C(0xff9a70):C(0xf2bc74));
            Text(1054,26,215,34,rules.Funds+" КРЕДИТОВ",22,C(0xf1d190),bold:true);
            Text(1055,65,215,20,"Тяга "+rules.Traction+" / 3  •  Бак "+rules.Tank+" / 3",15,C(0xa6c9bf));
            if(KeyButton(new Rect(1271,41,83,37),muted?"Без зв.":"Звук")) muted=!muted;

            string info;
            if(Time.unscaledTime<noticeUntil) info=notice;
            else if(hoverKind>=0 && rules.Traction<CleanupRules.Items[hoverKind].Traction)
                info=CleanupRules.Items[hoverKind].Name+": нужна тяга уровня "+CleanupRules.Items[hoverKind].Traction;
            else if(hoverKind>=0 || rules.Load==rules.Capacity) info="Не помещается. Вернись к станции и нажми E.";
            else if(rules.Collected==rules.Total) info="Мусора на площадке нет. Осталось разгрузить бак.";
            else if(closeDock) info="Станция    /    E — сдать мусор    /    F — выбрать улучшение";
            else info="WASD — движение  •  Зелёная площадка — переработка  •  Esc — пауза";
            Box(24,698,1352,80,C(0x142932,.96f));
            Text(45,704,1310,24,info,17,C(0xe4f0d7),true,bold:true);
            if(KeyButton(new Rect(470,736,145,30),"Разгрузка  [E]",true,closeDock)) Unload();
            if(KeyButton(new Rect(628,736,310,30),"Мастерская [F]",false,closeDock)) OpenWorkshop();
        }

        void Workshop()
        {
            Box(0,0,1400,800,C(0x10212a,.82f));
            Box(206,184,988,436,C(0x101f26,.99f));
            Box(206,184,988,4,C(0x72dbaa));
            Text(244,205,900,58,"Мастерская",42,C(0xd7f0b5),bold:true);
            Text(244,266,910,32,"Выбери улучшение     /     Баланс: "+rules.Funds+" кр.",22,C(0xf3e9c7));
            UpgradeCard(244,true);
            UpgradeCard(716,false);
            var hint=Time.unscaledTime<noticeUntil?notice:"1 / 2 — купить     ·     F / Esc — вернуться";
            Text(243,550,913,27,hint,18,C(0xb8d0c8),true);
            if(KeyButton(new Rect(577,583,246,28),"К уборке [F / Esc]")) shopOpen=false;
        }

        void UpgradeCard(float x,bool pull)
        {
            int rank=pull?rules.Traction:rules.Tank;
            int price=pull?rules.PullCost:rules.TankCost;
            bool available=price>0 && rules.Funds>=price;
            Color accent=pull?C(0x8de5bd):C(0xf1c57d);
            Box(x,318,440,217,C(0x1e333b));
            Box(x,318,440,3,accent);
            Text(x+20,330,395,37,(pull?"01  ТЯГА":"02  БАК")+"   "+rank+"/3",24,accent,bold:true);
            string stats;
            if(pull) {
                string radius=rules.Radius.ToString("0.00",System.Globalization.CultureInfo.GetCultureInfo("ru-RU"));
                string next=(rules.Radius+.32f).ToString("0.00",System.Globalization.CultureInfo.GetCultureInfo("ru-RU"));
                stats=price>0?"Радиус: "+radius+" → "+next:"Радиус: "+radius;
            } else stats=price>0?"Вместимость: "+rules.Capacity+" → "+(rank==1?14:23):"Вместимость: "+rules.Capacity;
            Text(x+20,372,398,33,stats,20,C(0xf3e9c7),bold:true);
            string desc=pull?(rank==1?"Подбирает банки и бутылки.":rank==2?"Подбирает тяжёлые коробки.":"Доступны все виды мусора."):"Меньше поездок к станции.";
            Text(x+20,410,400,29,desc,17,C(0xc0d6ce));
            string buy=price==0?"Максимальный уровень":available?"Купить за "+price+" кр. ["+(pull?1:2)+"]":"Нужно ещё "+(price-rules.Funds)+" кр. (цена "+price+")";
            if(KeyButton(new Rect(x+20,466,400,42),buy,available,available)) Upgrade(pull);
        }

        void Overlay(string title,string subtitle,string line1,string line2,string call,System.Action go)
        {
            Box(0,0,1400,800,C(0x10212a,.60f));
            Box(311,221,778,350,C(0x101f26,.97f));
            Box(311,221,778,4,C(0x72dbaa));
            Text(335,250,730,76,title,52,C(0xd7f0b5),true,bold:true);
            if(!string.IsNullOrEmpty(subtitle)) Text(335,328,730,31,subtitle,22,C(0xf3e9c7),true);
            Text(335,382,730,26,line1,19,C(0xb8d0c8),true);
            Text(335,415,730,26,line2,17,C(0xa7c2bd),true);
            if(KeyButton(new Rect(520,473,360,54),call,true)) go();
        }

        void Smoke()
        {
            try
            {
                if(view==null || robot==null || debris.Count!=rules.Total) throw new System.Exception("Scene bootstrap failed");
                for(int edge=0;edge<3;edge++)
                    if(level.GetChild(edge).GetComponent<SpriteRenderer>().sprite.texture.width!=4)
                        throw new System.Exception("Map perimeter is not a sharp rectangle");
                var shopCheck = new CleanupRules();
                if (shopCheck.TryUpgrade(true) || shopCheck.TryUpgrade(false))
                    throw new System.Exception("Upgrade allowed without funds");
                for(int n=0;n<8;n++) if(!shopCheck.TryCollect(0)) throw new System.Exception("Initial tank did not fill");
                shopCheck.Unload();
                if(!shopCheck.TryUpgrade(false)||shopCheck.Capacity!=14||shopCheck.Traction!=1||shopCheck.Funds!=0)
                    throw new System.Exception("Tank purchase or price failed");
                for(int n=0;n<12;n++) if(!shopCheck.TryCollect(0)) throw new System.Exception("Upgraded tank did not fill");
                shopCheck.Unload();
                if(!shopCheck.TryUpgrade(true)||shopCheck.Traction!=2||shopCheck.Capacity!=14||shopCheck.Funds!=0||!shopCheck.CanCollect(2))
                    throw new System.Exception("Traction purchase or unlock failed");
                for (int i=0;i<CleanupRules.Counts.Length;i++)
                {
                    var waste = new List<Debris>(debris);
                    foreach(var item in waste)
                    {
                        if (rules.Traction<CleanupRules.Items[item.Kind].Traction && !rules.TryUpgrade(true))
                            throw new System.Exception("Upgrade not affordable");
                        if (!rules.CanCollect(item.Kind)) rules.Unload();
                        if (!rules.TryCollect(item.Kind)) throw new System.Exception("Collect failed");
                    }
                    rules.Unload();
                    if(!rules.Clear) throw new System.Exception("Stage not won");
                    if(i+1<CleanupRules.Counts.Length) { if(!rules.TryNext()) throw new System.Exception("Next stage failed"); MakeStage(); }
                }
                if (!rules.Final) throw new System.Exception("Campaign did not finish");
                Debug.Log("MINI_DUMP_SMOKE_PASS");
                Application.Quit(0);
            }
            catch(System.Exception e) { Debug.LogException(e); Application.Quit(1); }
        }
    }
}
