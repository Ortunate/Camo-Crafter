using System;
using System.Globalization;
using System.Linq;

namespace CsSkin.Core
{
    // One shop-owned record. Monetary terms and event eligibility travel with the signed brief.
    public sealed class CrewOrder
    {
        public const string Key="cs_skin:crew_brief_v1";
        public const int CoolBonus=10,SapphireBonus=25;
        public int Signed,Due,Arrived=-1,Wallet,Escrow,Unit=40,Service=12,Bonus=CoolBonus,FeeRate=12;
        public bool Remote,Sapphire,Prepared,Declined,Closed;
        public int Cost,Gross,Fee,LeftBefore,Count;
        public string Pieces="",Supplied="",NativeLots="";
        public int NativePaid;
        public string Portrait="";
        public string SetAside="";
        public string Proof=>"crew/"+Signed+"/"+Due;
        public string Encode()=>string.Join("|",new[]{Signed,Due,Arrived,Wallet,Escrow,Unit,Service,Bonus,FeeRate,
            Remote?1:0,Sapphire?1:0,Prepared?1:0,Declined?1:0,Closed?1:0,Cost,Gross,Fee,LeftBefore,Count}
            .Select(x=>x.ToString(CultureInfo.InvariantCulture)))+"|"+Pieces+"|"+Supplied+"|"+NativePaid.ToString(CultureInfo.InvariantCulture)+"|"+NativeLots+"|"+Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(Portrait))+
            (SetAside.Length==0?"":"|"+SetAside);
        public static CrewOrder Read(string raw)
        {
            var f=raw.Split('|');
            if(f.Length!=24 && f.Length!=25)throw new FormatException("Unknown crew brief");
            var v=f.Take(19).Select(x=>int.Parse(x,CultureInfo.InvariantCulture)).ToArray();
            return new CrewOrder{Signed=v[0],Due=v[1],Arrived=v[2],Wallet=v[3],Escrow=v[4],Unit=v[5],Service=v[6],Bonus=v[7],
                FeeRate=v[8],Remote=v[9]!=0,Sapphire=v[10]!=0,Prepared=v[11]!=0,Declined=v[12]!=0,Closed=v[13]!=0,
                Cost=v[14],Gross=v[15],Fee=v[16],LeftBefore=v[17],Count=v[18],Pieces=f[19],Supplied=f[20],NativePaid=int.Parse(f[21],CultureInfo.InvariantCulture),NativeLots=f[22],Portrait=System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(f[23])),SetAside=f.Length==25?f[24]:""};
        }
        public (int gross,int fee) Quote(int shopCount,int bare,bool supplied,bool match,int substitute)
        {
            if(substitute>0)return (substitute,0);
            int gross=shopCount*Unit+(supplied?Service:0);
            if(shopCount+(supplied?1:0)==2 && match)gross+=gross*Bonus/100;
            int fee=(int)decimal.Round(Math.Max(0,gross-bare)*FeeRate/100m,0,MidpointRounding.AwayFromZero);
            return (gross,fee);
        }
    }
}
