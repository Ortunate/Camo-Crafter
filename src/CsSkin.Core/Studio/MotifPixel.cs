using System;

namespace CsSkin.Core
{
    // Levels denote ground, secondary ink, signature ink, and neutral exposure.
    // Along/across are material-local, never coordinates in the source atlas.
    internal static class MotifPixel
    {
        private static int Q(float p,int n)=>Math.Max(0,Math.Min(n-1,(int)(p*n)));
        private static int A(int n)=>Math.Abs(n);
        internal static int Sample(int variant,float u,float v,uint seed,bool tiny)
        {
            // Accents remain fixed; no repeated random stamp or palette-only variants.
            int x=Q(u,16),y=Q(v,8),a=Q(u,9),b=Q(v,4);
            switch(variant)
            {
                case 0: // isolated ember cells over two large charcoal planes
                    if(tiny)return a==2||a==7&&b==1?2:a>=5&&b>=2?1:0;
                    return (x==3&&y>=2&&y<=4)||(x>=11&&x<=12&&y==5)||(x==14&&y==2)?2:
                        (x<7&&y>=4)||(x>=9&&y<=2)?1:0;
                case 1: // neighboring moss blocks advancing from one end
                    int retreat=(int)(seed&1); // adjusts only the farthest small bud
                    int front=tiny?(b<=1?6:4):(y<=1?7:y<=3?11:y<=5?8:5);
                    int row=tiny?b:y,col=tiny?a:x;
                    if(!tiny&&row==2&&col==front+retreat)return 1;
                    return col>=front?0:col>=front-2-(row==1?1:0)?2:1;
                case 2: // parallel dune crest and lee shadow
                    int crest=x<5?4:x<11?3:2;
                    if(tiny)return b==2-a/5?2:b>2-a/5&&a<7?1:0;
                    return y==crest?2:y>crest&&y<=crest+3&&x<12?1:0;
                case 3: // staggered telegraph encoding; one intentional white terminal
                    if(tiny)return a==7&&b<=1?2:(a==2&&b>=2||a==4&&b<=1)?1:0;
                    return x>=13&&x<=14&&y<=3?2:
                      (x>=2&&x<=3&&y>=3)||(x>=6&&x<=7&&y<=4)||(x>=10&&x<=11&&y>=2&&y<=5)?1:0;
                case 4: // open-ring lichen, negative centers
                    int r1=tiny?A(a-3)+A(b-1):A(x-5)+A(y-3);
                    int r2=tiny?99:A(x-12)+A(y-5);
                    return (r1==(tiny?1:3)&&(tiny?a!=2:y!=1))||(r2==2&&x!=13)?2:r1>(tiny?1:3)&&r1<(tiny?3:5)?1:0;
                case 5: // two wave heads with deliberately different levels
                    int step=tiny?(a<2?3:a<4?2:a<6?1:a<8?2:3):
                        (x<3?6:x<6?5:x<9?2:x<12?4:x<14?3:5);
                    int across=tiny?b:y;
                    if(across==step)return 2;
                    if(across>step)return 1;
                    return 0;
                case 6: // staggered bricks and one fixed chipped corner
                    int height=tiny?b:y;
                    int offset=tiny?((height&1)*2):((height/2&1)*2);
                    int brick=(tiny?a:x)+offset;
                    if((tiny?a==4&&b==1:x==8&&y==3))return 3;
                    if(brick%5==0||(!tiny&&height%2==0))return 1;
                    return (tiny?b==1:y==3||y==5)?2:0;
                case 7: // broad chalk field with a dark knockout stair
                    if(tiny)return a>=3&&a<=5 && b>=1 && b<=(a==3?1:2)?0:b==3?1:2;
                    int tall=x<7?2:x<10?4:5;
                    return x>=4&&x<=12&&y>=2&&y<=tall?0:y>=7||x<=1?1:2;
                default:return 0;
            }
        }
    }
}
