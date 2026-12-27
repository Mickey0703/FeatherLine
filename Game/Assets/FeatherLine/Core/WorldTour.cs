using System;

namespace FeatherLine {
    // Keep this layout identical to v0.9.4 for strict validation before conversion.
    [Serializable]
    public class Tour094 {
        public string[] names;
        public int[] form,points,wins,losses,titles;
        public int[] strength,draw,scores;
        public int version,seed,serial,cash,skill;
        public string card,athlete;
        public string[] news,champions,leaders;
    }

    [Serializable]
    public sealed class Meeting {
        public int rival,year,stop,round,won,lost;
        public bool simulated;
        public string games;
    }

    [Serializable]
    public sealed class WorldTour : Tour094 {
        public static readonly string[] Stops={"吉隆坡公开赛","新加坡大师赛","东京公开赛","哥本哈根大师赛","巴黎世界冠军赛","上海年终总决赛"};
        public static readonly string[] Countries={"CHN","JPN","DEN","MAS","FRA","IND","KOR","INA"};
        public static readonly string[] Styles={"均衡","强攻","拉吊","防反","网前","突击","假动作"};
        static readonly string[] roster={"WU","ITO","BO","TAN","LEO","RAJ","KIM","ADI","LIN","SATO","LUND","GOH","NOEL","DEV","PARK","BIMA"};
        public static int Association(int id){return id%Countries.Length;}
        public static int Style(int player){return player%Styles.Length;}
        public int match,legacyStops,fatigue,prepared,yearWins,goalMoney,prizeMoney,expenses,seasonTitles;
        public int[] race,streak,meetCount,finalOrder;
        public string[] seasons;
        public float[] lateral,shortBias;
        public Meeting[] meetings;
        public int Year {get{return 2028+champions.Length/6;}}
        public int Stop {get{return champions.Length%6;}}
        public int Size {get{return scores.Length+1;}}
        public int MatchIndex {get{return match;}}
        public int RoundIndex(int i){return i-Size+8;}
        public bool Final {get{return match==Size-2;}}
        public int A {get{return draw[2*match];}}
        public int B {get{return draw[2*match+1];}}
        public bool PlayerMatch {get{return A==0 || B==0;}}
        public int Near {get{return B==0?0:A;}}
        public int Far {get{return B==0?A:B;}}
        public int MatchSeed {get{return unchecked(seed+serial*7919);}}
        public int Weight {get{return Stop>=4?3:Stop%2+1;}}
        public int Award {get{int r=RoundIndex(match);return Weight*(r<0?50:r<4?100:r<6?200:400);}}
        public static string Round(int i){return i<0?"十六强赛":i<4?"八强赛":i<6?"半决赛":"决赛";}
        public static WorldTour Start(string tag,string card,int seed,CampusSeason school){
            var t=new WorldTour{version=2,card=card,seed=seed,cash=300,athlete=Guid.NewGuid().ToString("N"),
                names=(string[])roster.Clone(),points=new[]{0,230,430,120,300,160,500,200,90,210,360,180,70,150,260,130},
                strength=new[]{2,2,3,1,2,1,3,2,1,2,3,2,1,1,2,2},form=new int[16],wins=new int[16],losses=new int[16],titles=new int[16],
                news=new string[8],champions=new string[0],leaders=new string[0]};
            t.names[0]=tag;
            if(school!=null && school.pro && school.Done){
                t.cash=school.cash;t.skill=school.skill;t.athlete=school.athlete;
            }
            t.InitCareer();t.MakeDraw();return t;
        }
        void InitCareer(){
            seasons=new string[0];finalOrder=new int[0];
            race=new int[16];streak=new int[16];meetCount=new int[16];
            lateral=new float[16];shortBias=new float[16];meetings=new Meeting[0];
        }
        public static WorldTour Upgrade(Tour094 old){
            if(old==null || old.version!=1 || old.serial<0 || old.champions==null || old.champions.Length!=old.serial/7 ||
                old.draw==null || old.draw.Length!=15 || old.scores==null || old.scores.Length!=7 ||
                old.names==null || old.names.Length!=8)return null;
            var t=Start(old.names[0],old.card,old.seed,null);
            t.serial=old.serial;t.match=old.serial%7;t.legacyStops=old.champions.Length+1;
            t.athlete=old.athlete;t.cash=old.cash;t.skill=old.skill;t.champions=old.champions;t.leaders=old.leaders;
            t.seasons=new string[t.leaders==null?0:t.leaders.Length];
            t.draw=old.draw;t.scores=old.scores;t.news=old.news;
            Array.Copy(old.names,t.names,8);
            int[][] from={old.form,old.points,old.wins,old.losses,old.titles,old.strength};
            int[][] to={t.form,t.points,t.wins,t.losses,t.titles,t.strength};
            for(int i=0;i<from.Length;i++){
                if(from[i]==null || from[i].Length!=8)return null;
                Array.Copy(from[i],to[i],8);
            }
            // Old saves lack a separate race. Count only verifiable wins in the open draw.
            for(int i=0;i<t.match;i++){
                int winner=t.draw[i+8];if(winner<0 || winner>=8)return null;
                if(t.Stop!=5)t.race[winner]+=t.Weight*(i<4?100:200);
            }
            if(t.Stop==5){
                t.finalOrder=new int[16];
                for(int i=0;i<16;i++)t.finalOrder[i]=i;
            }
            return t.Valid()?t:null;
        }
        static int Fixtures(int stops){return stops/6*82+stops%6*15;}
        public bool Valid(){
            if(version!=2 || serial<0 || cash<0 || string.IsNullOrEmpty(athlete) || fatigue<0 || fatigue>100 ||
                skill<0 || skill>40 || yearWins<0 || yearWins>23 || seasonTitles<0 || seasonTitles>yearWins ||
                seasonTitles>5 || expenses<0 || goalMoney<0 || prizeMoney<0 ||
                prepared<0 || prepared>3 || names==null || names.Length!=16 || draw==null || scores==null ||
                champions==null || leaders==null || leaders.Length!=champions.Length/6 || legacyStops<0 ||
                legacyStops>champions.Length+1 || news==null || news.Length!=8 || meetings==null || seasons==null || seasons.Length!=leaders.Length ||
                finalOrder==null || finalOrder.Length!=(Stop==5?16:0) ||
                shortBias==null || shortBias.Length!=16 || lateral==null || lateral.Length!=16)return false;
            int old=Math.Min(legacyStops,champions.Length);
            if(serial!=old*7+Fixtures(champions.Length)-Fixtures(old)+match ||
                Size!=(Stop==5 || legacyStops>champions.Length?8:16) || draw.Length!=2*Size-1 || match<0 || match>=scores.Length)return false;
            foreach(int[] list in new[]{form,points,wins,losses,titles,strength,race,streak,meetCount})if(list==null || list.Length!=16)return false;
            int mask=0;
            for(int i=0;i<16;i++){
                if(float.IsNaN(lateral[i]) || float.IsNaN(shortBias[i]) || wins[i]<0 || losses[i]<0 || meetCount[i]<0)return false;
                if(string.IsNullOrEmpty(names[i]) || names[i].Length>10 || points[i]<0 || race[i]<0 || Math.Abs((double)lateral[i])>1 || Math.Abs((double)shortBias[i])>1)return false;
                if(streak[i]>wins[i] || streak[i]<-losses[i] || wins[i]>serial || losses[i]>serial ||
                    meetCount[i]>meetings.Length || titles[i]<0 || form[i]<-1 || form[i]>1 || strength[i]<0 || strength[i]>4)return false;
                if(i>=Size)continue;
                if(draw[i]<0 || draw[i]>=(legacyStops>champions.Length?8:16) || (mask&(1<<draw[i]))!=0)return false;
                mask|=1<<draw[i];
            }
            for(int i=0;i<scores.Length;i++){
                if(i>=match){if(draw[Size+i]!=-1 || scores[i]!=0)return false;continue;}
                int a=scores[i]/10,b=scores[i]%10;
                if(!ScoreOk(a,b) || draw[Size+i]!=draw[2*i+(a>b?0:1)])return false;
            }
            if(Stop==5){
                // Recover the ranking at the end of Paris. Shanghai adds world points
                // but cannot change qualification. Legacy finals keep their original draw.
                if(legacyStops<=champions.Length){
                    var prior=(int[])points.Clone();
                    for(int i=0;i<match;i++){
                        int winner=draw[Size+i];
                        prior[winner]-=Weight*(i<4?100:200);
                        if(prior[winner]<0)return false;
                    }
                    var qualified=Rank(true,prior);
                    for(int i=0;i<16;i++)if(qualified[i]!=finalOrder[i])return false;
                }
                int seen=0;
                for(int i=0;i<16;i++){
                    int n=finalOrder[i];
                    if(n<0 || n>=16 || (seen&(1<<n))!=0 || (i<8 && (mask&(1<<n))==0))return false;
                    seen|=1<<n;
                }
            }
            if(prepared!=0 && !PlayerMatch)return false;
            for(int i=0;i<Math.Min(serial,news.Length);i++)if(news[i]==null)return false;
            foreach(var m in meetings)if(m==null || m.rival<1 || m.rival>=16 || m.stop<0 || m.stop>=6 || !ScoreOk(m.won,m.lost))return false;
            return true;
        }
        public int[] Order(bool season=false){
            if(season && finalOrder.Length==16)return (int[])finalOrder.Clone();
            return Rank(season,points);
        }
        int[] Rank(bool season,int[] world){
            var order=new int[16];for(int i=0;i<16;i++)order[i]=i;
            Array.Sort(order,delegate(int a,int b){
                int cmp=season?race[b].CompareTo(race[a]):0;
                if(cmp==0)cmp=world[b].CompareTo(world[a]);
                if(cmp==0)cmp=titles[b].CompareTo(titles[a]);
                return cmp!=0?cmp:a.CompareTo(b);
            });
            return order;
        }
        void MakeDraw(){
            int n=Stop==5?8:16;
            finalOrder=new int[0];
            var order=Order(n==8);var rng=new Random(MatchSeed);
            if(n==8)finalOrder=(int[])order.Clone();
            for(int i=n-1;i>n/2;i--){int j=rng.Next(n/2,i+1),tmp=order[i];order[i]=order[j];order[j]=tmp;}
            int[] slots=n==8?new[]{0,7,3,4,2,5,1,6}:new[]{0,15,7,8,4,11,3,12,2,13,5,10,6,9,1,14};
            draw=new int[2*n-1];scores=new int[n-1];match=0;
            for(int i=0;i<n;i++)draw[i]=order[slots[i]];
            if(serial==0){
                int offset=Array.IndexOf(draw,0)&14;
                for(int i=0;i<n;i++)draw[i]=order[slots[i^offset]];
            }
            for(int i=n;i<draw.Length;i++)draw[i]=-1;
        }
        public bool Prepare(int choice){
            if(!PlayerMatch || prepared!=0 || choice<1 || choice>3)return false;
            int fee=choice==1?150:choice==3?250:0;
            if(cash<fee || choice==1 && (fatigue>80 || skill>=40) || choice!=1 && fatigue==0)return false;
            cash-=fee;expenses+=fee;prepared=choice;
            if(choice==1){skill++;fatigue+=20;}
            else fatigue=Math.Max(0,fatigue-(choice==2?25:55));
            return true;
        }
        public int Level(int i,int rival){
            int edge=((i-rival+18)%3==1?1:0);
            int readiness=i==0?skill/16-fatigue/45:0;
            return Math.Max(0,Math.Min(4,strength[i]+form[i]+edge+readiness));
        }
        static bool ScoreOk(int a,int b){return Math.Max(a,b)==2 && Math.Min(a,b)>=0 && a!=b;}
        public bool Settle(int expected,int home,int away,Singles played=null){
            if(expected!=serial || !ScoreOk(home,away))return false;
            int a=Near==A?home:away,b=Near==A?away:home;
            int winner=a>b?A:B,loser=a>b?B:A,m=match,round=RoundIndex(m),year=Year,stop=Stop;
            draw[m+Size]=winner;scores[m]=10*a+b;
            bool upset=points[loser]-points[winner]>=300;
            points[winner]+=Award;
            if(Stop!=5)race[winner]+=Award;
            string extra="";
            if(PlayerMatch){
                int id=Far;bool win=winner==0;
                if(win){
                    wins[id]++;yearWins++;cash+=Award*5;prizeMoney+=Award*5;
                    if(Final)seasonTitles++;
                    int bonus=yearWins==3?500:0;
                    if(Final && seasonTitles==1)bonus+=1000;
                    if(bonus>0){cash+=bonus;goalMoney+=bonus;extra="    目标奖金 +"+bonus;}
                }else losses[id]++;
                if(win && streak[id]<=-2)extra+="    终结连败";
                if(!win && streak[id]>=2)extra+="    连胜中断";
                streak[id]=win?Math.Max(0,streak[id])+1:Math.Min(0,streak[id])-1;
                if(Math.Abs(streak[id])>=2)extra+="    对阵 "+names[id]+"  "+Math.Abs(streak[id])+(win?" 连胜":" 连败");
                Array.Resize(ref meetings,meetings.Length+1);
                meetings[meetings.Length-1]=new Meeting{rival=id,year=year,stop=stop,round=round,won=home,lost=away,
                    simulated=played==null,games=played==null?"":string.Join("  ",played.Games.ToArray())};
                if(played!=null && played.Brain.Observations>0){
                    float weight=meetCount[id]==0?1:.45f;
                    lateral[id]+=weight*((float)played.Brain.MatchSide-lateral[id]);
                    shortBias[id]+=weight*((float)played.Brain.MatchDepth-shortBias[id]);meetCount[id]++;
                }
                fatigue=Math.Min(100,fatigue+(home+away==3?28:18));prepared=0;
            }
            var rng=new Random(MatchSeed);
            form[winner]=Math.Min(1,form[winner]+rng.Next(2));form[loser]=Math.Max(-1,form[loser]-rng.Next(2));
            string result=names[winner]+"  2 : "+Math.Min(a,b)+(upset?"  爆冷击败 ":"  击败 ")+names[loser];
            if(Final){
                titles[winner]++;
                Array.Resize(ref champions,champions.Length+1);
                champions[champions.Length-1]=names[winner];
                result+=titles[winner]==1?"  首次夺冠":"  夺冠";
            }
            Array.Copy(news,0,news,1,news.Length-1);
            news[0]=year+"  "+Stops[stop]+"  "+Round(round)+"    "+result+(extra==""?"":"\n"+names[0]+extra);
            serial++;match++;
            if(match==scores.Length){
                fatigue=Math.Max(0,fatigue-36);
                if(Stop==0){
                    var ranking=Order();
                    Array.Resize(ref leaders,leaders.Length+1);leaders[leaders.Length-1]=names[ranking[0]];
                    Array.Resize(ref seasons,seasons.Length+1);
                    seasons[seasons.Length-1]=names[0]+"   年终第 "+(Array.IndexOf(ranking,0)+1)+" 名    "+yearWins+" 胜    "+seasonTitles+" 冠    净收入 "+(prizeMoney+goalMoney-expenses);
                    for(int i=0;i<16;i++)points[i]/=2;
                    for(int i=1;i<16;i++)strength[i]=Math.Max(1,Math.Min(3,strength[i]+rng.Next(-1,2)));
                    Array.Clear(race,0,16);fatigue=yearWins=seasonTitles=goalMoney=prizeMoney=expenses=0;
                }
                for(int i=1;i<16;i++)form[i]=rng.Next(-1,2);
                MakeDraw();
            }
            return true;
        }
        public bool Simulate(int expected){
            if(expected!=serial)return false;
            int a=0,b=0;var rng=new Random(MatchSeed);
            while(a<2 && b<2){
                if(rng.Next(100)<50+8*(Level(Near,Far)-Level(Far,Near)))a++;else b++;
            }
            return Settle(expected,a,b);
        }
    }
}
