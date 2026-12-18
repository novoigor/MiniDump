using UnityEngine;

namespace MiniDump
{
    internal sealed class MiniDumpArt
    {
        readonly Sprite square, disc, round, ring;
        public MiniDumpArt()
        {
            square = Make("Плитка", 4, (x, y) => true);
            disc = Make("Круг", 48, (x, y) => x * x + y * y <= .95f);
            round = Make("Скруглённый квадрат", 48, (x, y) =>
                Mathf.Pow(Mathf.Max(Mathf.Abs(x) - .70f, 0), 2) +
                Mathf.Pow(Mathf.Max(Mathf.Abs(y) - .70f, 0), 2) <= .075f);
            ring = Make("Радиус уборки", 128, (x, y) =>
            {
                float d = x * x + y * y;
                return d < .98f && d > .916f && Mathf.Cos(Mathf.Atan2(y, x) * 24f) > -.18f;
            });
        }

        static Sprite Make(string name, int n, System.Func<float,float,bool> mask)
        {
            var t = new Texture2D(n,n,TextureFormat.RGBA32,false) { name = name, filterMode = FilterMode.Bilinear };
            var p = new Color32[n*n];
            for(int y=0;y<n;y++) for(int x=0;x<n;x++)
            {
                int hits=0;
                for(int a=0;a<2;a++) for(int b=0;b<2;b++)
                    if(mask((x + a*.5f+.25f)/n*2f-1, (y + b*.5f+.25f)/n*2f-1)) hits++;
                p[y*n+x] = new Color32(255,255,255,(byte)(hits*255/4));
            }
            t.SetPixels32(p); t.Apply(false,false);
            var sprite = Sprite.Create(t,new Rect(0,0,n,n),new Vector2(.5f,.5f),n,0,SpriteMeshType.FullRect);
            t.Apply(false,true);
            return sprite;
        }

        public static Color Hex(uint v, float a = 1) =>
            new Color(((v >> 16)&255)/255f, ((v >> 8)&255)/255f, (v&255)/255f, a);

        public static Transform Node(string name, Transform parent, Vector2 center)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent,false);
            g.transform.localPosition = center;
            return g.transform;
        }

        public SpriteRenderer Shape(Transform p, string name, float x,float y,float w,float h,Color c,int order=0,int form=0)
        {
            Transform t = Node(name,p,new Vector2(x,y));
            t.localScale = new Vector3(w,h,1);
            var sr = t.gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = form == 1 ? disc : form == 2 ? round : form == 3 ? ring : square;
            sr.sortingOrder = order;
            sr.color = c;
            return sr;
        }

        public void Line(Transform p, Vector2 a, Vector2 b, float width, Color c, int order=0)
        {
            var middle=(a+b)*.5f; var d=b-a;
            Shape(p,"Штрих",middle.x,middle.y,d.magnitude,width,c,order).transform.localRotation =
                Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
        }

        public Transform Robot(Transform p)
        {
            var t=Node("Робот",p,Vector2.zero);
            Shape(t,"Тень",.04f,-.10f,1.10f,.94f,Hex(0x10232b,.46f),39,1);
            Shape(t,"Левое колесо",-.35f,-.11f,.22f,.66f,Hex(0x18272c),40,2);
            Shape(t,"Правое колесо",.35f,-.11f,.22f,.66f,Hex(0x18272c),40,2);
            Shape(t,"Щётка",0,.44f,.60f,.23f,Hex(0x24352e),41,2);
            for (int i=0;i<5;i++) Shape(t,"Зубец",(i-2)*.10f,.45f,.04f,.13f,Hex(0xd29d56),42);
            Shape(t,"Корпус",0,0,.79f,.84f,Hex(0x13796c),43,2);
            Shape(t,"Верх корпуса",0,.043f,.70f,.74f,Hex(0x47d7ac),44,2);
            Shape(t,"Панель",0,.081f,.52f,.35f,Hex(0x163f43),45,2);
            Shape(t,"Фара",-.12f,.09f,.07f,.09f,Hex(0xe4fd94),46,2);
            Shape(t,"Фара",.12f,.09f,.07f,.09f,Hex(0xe4fd94),46,2);
            Shape(t,"Крышка бака",0,-.18f,.31f,.12f,Hex(0x1da784),45,2);
            return t;
        }

        public Transform Trash(Transform p, Vector2 spot, int kind, float rotation)
        {
            Transform t=Node(CleanupRules.Items[kind].Name,p,spot);
            t.localRotation=Quaternion.Euler(0,0,rotation);
            float w=kind==4 ? .65f : .45f;
            Shape(t,"Тень",.05f,-.055f,w*1.12f,w*.64f,Hex(0x0f252e,.47f),20,1);
            if(kind==0 || kind==1)
            {
                Shape(t,"Край",0,0,.46f,.40f,Hex(0x26373e),21,2);
                Shape(t,"Упаковка",0,.013f,.405f,.345f,Hex(kind==0 ? 0xf1df9dU : 0xf18e7cU),22,2);
                Line(t,new Vector2(-.12f,.06f),new Vector2(.12f,-.08f),.035f,Hex(kind==0 ? 0xbd9b60U : 0xffc692U),23);
            }
            else if(kind==2)
            {
                Shape(t,"Банка",0,0,.30f,.50f,Hex(0xc95a48),22,2);
                Shape(t,"Этикетка",.008f,0,.24f,.27f,Hex(0xefa172),23,2);
                Shape(t,"Крышка",0,.205f,.26f,.075f,Hex(0xfde5b7),24,2);
            }
            else if(kind==3)
            {
                Shape(t,"Бутылка",0,-.04f,.35f,.48f,Hex(0x3daadd),22,2);
                Shape(t,"Этикетка",0,-.06f,.32f,.11f,Hex(0x8be4dd),23,2);
                Shape(t,"Горлышко",0,.225f,.17f,.13f,Hex(0x8be4dd),22,2);
                Shape(t,"Крышка",0,.29f,.19f,.07f,Hex(0x4d6fa2),23,2);
            }
            else
            {
                Shape(t,"Контур коробки",0,0,.69f,.59f,Hex(0x775038),21,2);
                Shape(t,"Картон",0,.022f,.62f,.51f,Hex(0xe1a059),22,2);
                Shape(t,"Скотч",0,.025f,.15f,.51f,Hex(0xf6cb83),23);
                Shape(t,"Бирка",.165f,-.10f,.16f,.09f,Hex(0xfcdfb3),23,2);
            }
            return t;
        }

        public void Dock(Transform t)
        {
            Shape(t,"Площадка станции",0,0,3.8f,2.95f,Hex(0x12363e),2,2);
            Shape(t,"Площадка станции",0,.015f,3.57f,2.72f,Hex(0x2d5a5d),3,2);
            for (int i=0;i<6;i++) Line(t,new Vector2(-1.35f+i*.54f,-1.15f),new Vector2(-1.13f+i*.54f,-.91f),.08f,Hex(0xa6c671),4);
            Shape(t,"Приёмник",0,.49f,2.13f,.91f,Hex(0x162f3a),5,2);
            Shape(t,"Корпус приёмника",0,.55f,1.98f,.77f,Hex(0x409a93),6,2);
            Shape(t,"Отсек приёмника",0,.44f,1.42f,.27f,Hex(0x13292d),7,2);
            Shape(t,"Панель приёмника",0,.70f,.81f,.15f,Hex(0xaee286),7,2);
            for (int i=-1;i<=1;i++) Shape(t,"Стрелка",i*.55f,-.52f,.23f,.23f,Hex(0xaee286,.48f),4,1);
        }

        public AudioClip Tone(string name, float first, float last, float seconds)
        {
            int rate=22050,n=Mathf.RoundToInt(rate*seconds);
            var buffer=new float[n];
            float phase=0;
            for(int i=0;i<n;i++)
            {
                float x=(float)i/n; phase += 2*Mathf.PI*Mathf.Lerp(first,last,x)/rate;
                buffer[i]=(.71f*Mathf.Sin(phase)+.17f*Mathf.Sin(phase*2f))*.22f*
                    Mathf.Min(1,x*34)*Mathf.Pow(1-x,2.3f);
            }
            var clip=AudioClip.Create(name,n,1,rate,false); clip.SetData(buffer,0); return clip;
        }
    }
}
