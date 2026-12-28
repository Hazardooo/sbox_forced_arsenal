using System;

public sealed partial class AkRange
{
    SoundFile shot, click, ring;
    void Click() => Sound.PlayFile(click);

    void BuildAudio()
    {
        SoundFile Make(string name,float length,Func<float,float,float> sample)
        {
            var data=new byte[2*(int)(length*44100)];
            float low=0;
            for(int i=0;i<data.Length/2;i++)
            {
                low=low*.78f+Noise()*.22f;
                short v=(short)(Math.Clamp(sample(i/44100f,low),-.86f,.86f)*28000);
                data[2*i]=(byte)v;
                data[2*i+1]=(byte)(v>>8);
            }
            return SoundFile.FromPcm(name,data,new SoundFile.PcmOptions{Channels=1,Bits=16,Rate=44100});
        }
        shot=Make("fa_rifle",.55f,(t,n)=>
            (.64f*MathF.Sin(6.283f*t*(76+95*MathF.Exp(-60*t)))+n*2.7f)*MathF.Exp(-27*t)
            + Noise()*.56f*MathF.Exp(-114*t)+n*.53f*MathF.Exp(-9*t));
        click=Make("fa_latch",.13f,(t,n)=> (.38f*Noise()+.14f*MathF.Sin(t*7300))*MathF.Exp(-65*t)
            + n*.56f*MathF.Exp(-94*MathF.Abs(t-.043f)));
        ring=Make("fa_steel",.33f,(t,n)=> (.14f*MathF.Sin(t*6720)+.07f*MathF.Sin(t*11100)+n*.12f)*MathF.Exp(-14*t));
    }

    void DrawHud()
    {
        using var hud=cam.BeginHud();
        var size=hud.Bounds.Size;
        var mid=size/2;
        float unit=Math.Clamp(size.y/840f,.74f,1.5f);
        var ink=new Color(.025f,.038f,.045f,.84f);
        var light=new Color(.94f,.95f,.91f);
        var accent=new Color(1,.66f,.22f);
        void Line(Painter p,Vector2 a,Vector2 b,float w,Color col)
        {
            p.Stroke=Stroke.Solid(col,w*unit);
            p.Line(a,b);
        }
        void Label(Painter p,string str,Vector2 at,float scale,Color color,TextFlag flag)
        {
            float x=at.x-(flag==TextFlag.Center?400:flag==TextFlag.RightCenter?800:0);
            var rect=new Rect(x,at.y-25,800,50);
            p.TextStyle=new TextStyle("Roboto",scale*unit,color){ Alignment=flag|TextFlag.SingleLine };
            p.Text(str,rect);
        }
        bool active=Equipped && reload<=0 && attach<=0 && !low && sprint<.25f && deploy>.96f;
        if(active)
        {
            if(Holo && Aim>.91f && !Third)
            {
                var red=new Color(1,.10f,.04f);
                Vector2 Point(int i)=>mid+new Vector2(MathF.Cos(i*MathF.PI/20),MathF.Sin(i*MathF.PI/20))*15*unit;
                for(int i=0;i<40;i++)Line(hud,Point(i),Point(i+1),1.6f,red);
                Line(hud,mid-new Vector2(1,0),mid+new Vector2(1,0),3,red);
            }
            else if(Aim<.75f || Third)
            {
                float gap=(6+kick*13+movement*4)*unit;
                for(int i=0;i<4;i++)
                {
                    var v=new Vector2(MathF.Cos(i*1.5708f),MathF.Sin(i*1.5708f));
                    Line(hud,mid+v*gap,mid+v*(gap+6*unit),3.7f,ink);
                    Line(hud,mid+v*gap,mid+v*(gap+6*unit),1.8f,light);
                }
            }
        }
        if(hitTime>0)
            for(int i=0;i<4;i++)
            {
                var v=new Vector2(MathF.Cos(.7854f+i*1.5708f),MathF.Sin(.7854f+i*1.5708f));
                Line(hud,mid+v*9*unit,mid+v*18*unit,2,lethal?accent:light);
            }
        var state=!Equipped?"ОРУЖИЕ УБРАНО":reload>0?"ПЕРЕЗАРЯДКА":attach>0?"ПРИЦЕЛ":low?"ОРУЖИЕ ОПУЩЕНО":Ammo==0?(Reserve>0?"R   ПЕРЕЗАРЯДИТЬ":"F   ПОПОЛНИТЬ ЗАПАС"):modeTime>0?(Auto?"АВТО":"ОДИНОЧНЫЙ"):"";
        if(state.Length>0) Label(hud,state,mid+new Vector2(0,67)*unit,17,accent,TextFlag.Center);
        if(reload>0)
        {
            var x=mid+new Vector2(-72,86)*unit;
            Line(hud,x,x+new Vector2(144,0)*unit,4,ink);
            Line(hud,x,x+new Vector2(144*(1-reload/duration),0)*unit,4,accent);
        }
        var edge=size-new Vector2(24,41)*unit;
        Line(hud,edge-new Vector2(243,0)*unit,edge,58,ink);
        Label(hud,"АК-47",edge-new Vector2(225,11)*unit,18,light,TextFlag.LeftCenter);
        Label(hud,Auto?"АВТО":"ОДИН",edge-new Vector2(225,-11)*unit,13,accent,TextFlag.LeftCenter);
        Label(hud,$"{Ammo:00}",edge-new Vector2(86,0)*unit,35,Ammo<=5?accent:light,TextFlag.RightCenter);
        Label(hud,$"/  {Reserve}",edge-new Vector2(16,-3)*unit,19,light,TextFlag.RightCenter);
        Line(hud,new Vector2(22,39)*unit,new Vector2(211,39)*unit,34,ink);
        Label(hud,$"МИШЕНИ    {Score:00}",new Vector2(36,39)*unit,17,accent,TextFlag.LeftCenter);
        if(help && Aim<.35f && size.x>780*unit)
        {
            var x=new Vector2(22,size.y-41*unit);
            Line(hud,x,x+new Vector2(545,0)*unit,58,ink);
            Label(hud,"ЛКМ  Огонь     ПКМ  Прицел     R  Магазин     B  Режим     T  Оптика",x+new Vector2(13,-11)*unit,14,light,TextFlag.LeftCenter);
            Label(hud,"Shift  Бег     1  Убрать     Alt  Опустить     C  Камера     F  Патроны     H  Скрыть",x+new Vector2(13,11)*unit,14,light,TextFlag.LeftCenter);
        }
    }
}
