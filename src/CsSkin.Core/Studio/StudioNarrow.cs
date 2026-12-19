using System;

namespace CsSkin.Core
{
    // Targeted offline study layouts. A row here is not runtime permission.
    internal static class StudioNarrow
    {
        private static bool Is(string model,string a,string b)=>model==a||model==b;
        internal static bool UsesBank(int n,string name)=>n switch
        {
            1=>name=="small_flash",
            4=>Is(name,"small_flash","10mm_mag_view")||Is(name,"pipe","c4"),
            7 or 8 or 86=>Is(name,"small_smoke","small_flash"),
            10=>name=="10mm_mag_view",
            96=>name=="c4",
            73=>Is(name,"small_smoke","small_flash")||name=="10mm_mag_view",
            _=>false
        };
        internal sealed class Bank
        {
            internal readonly bool[] Pixels;
            internal readonly int U0,U1,V0,V1;
            internal Bank(bool[] p,int u0,int u1,int v0,int v1)
            {Pixels=p;U0=u0;U1=u1;V0=v0;V1=v1;}
        }
        internal static Bank? Select(byte[] legal,int w,int h,bool vertical)
        {
            // Consider only true inner banks. Discover 4-connected components
            // using stable native order; no interpolation across a mask hole.
            var seen=new bool[w*h];
            var queue=new int[seen.Length]; var best=new int[seen.Length];
            int score=0, count=0, u0=0,u1=0,v0=0,v1=0;
            bool Inside(int i)=>i>=w&&i<legal.Length-w&&i%w>0&&i%w<w-1&&legal[i]==1 &&
                legal[i-1]==1&&legal[i+1]==1&&legal[i-w]==1&&legal[i+w]==1;
            for(int i=0;i<seen.Length;i++)
            {
                if(seen[i]||!Inside(i)) continue;
                int first=0,last=0,a0=int.MaxValue,a1=-1,b0=int.MaxValue,b1=-1; Push(i);
                while(first<last)
                {
                    int p=queue[first++],x=p%w,y=h-1-p/w;
                    int a=vertical?y:x,b=vertical?x:y;
                    a0=Math.Min(a0,a); a1=Math.Max(a1,a); b0=Math.Min(b0,b); b1=Math.Max(b1,b);
                    if(x>0)Push(p-1);if(x+1<w)Push(p+1);
                    if(p>=w)Push(p-w);if(p+w<seen.Length)Push(p+w);
                }
                if(last<6||a1-a0<2)continue;
                int next=last*3+Math.Min(a1-a0,12)+Math.Min(b1-b0,5)*2;
                if(next<=score)continue;
                score=next;count=last;u0=a0;u1=a1;v0=b0;v1=b1;Array.Copy(queue,best,last);
                void Push(int p)
                {
                    if(seen[p]||!Inside(p))return;
                    seen[p]=true;queue[last++]=p;
                }
            }
            if(count==0)return null;
            var selected=new bool[seen.Length];
            for(int i=0;i<count;i++)selected[best[i]]=true;
            return new Bank(selected,u0,u1,v0,v1);
        }
        internal static int Sample(int number,float u,float v)
        {
            // Samples below are scoped to a single inner component. A one-pixel
            // transverse axis uses v=0.5; no exterior pigment is ever restored.
            switch(number)
            {
                case 1:
                    return u>.22f+.12f*v&&u<.73f-.13f*v&&v>.15f&&v<.89f?2:u>.10f&&u<.86f?1:0;
                case 4:
                    float pent=u+.22f*(v-.5f);
                    return pent>.24f && pent<.73f && u+v>.43f && v<.86f ? (v<.66f&&u>.36f?2:1)
                        :pent>.08f&&pent<.80f&&v>.18f?1:0;
                case 7:
                    return Math.Abs(u-.55f)+.36f*Math.Abs(v-.5f)<.24f?2:(u<.55f?v>.37f:v<.69f)?1:0;
                case 8:
                    return u>.53f+.21f*(1-v)&&u<.94f?2:u>.42f&&v>.20f?1:0;
                case 73:
                    float h=Math.Abs(u-.5f)+.50f*Math.Abs(v-.5f);
                    if(h>.44f)return 0;
                    return v<.75f&&u>.15f&&u<.85f?2:1;
                case 86:
                    return Math.Abs(v-(.40f+.19f*u))<.39f && (u>.09f&&u<.35f||u>.47f&&u<.86f)?2:
                        v>.31f&&v<.68f?1:0;
                case 10:
                    // A flattened main glaze drip and one truncated drip on the bank.
                    if(v>.19f&&v<.85f && (u>.27f&&u<.58f||u>.73f&&u<.88f&&v<.55f))return 2;
                    return v<.44f?1:0;
                case 96:
                    // An illuminated door rests on a widening perspective wedge.
                    if(u>.33f&&u<.65f&&v>.15f&&v<.68f)return 2;
                    return v>=.48f&&Math.Abs(u-.50f)<.08f+(v-.45f)*.59f?1:0;
                default:return 0;
            }
        }
    }
}
