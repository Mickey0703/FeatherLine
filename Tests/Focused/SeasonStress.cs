using System;
using FeatherLine;

static class SeasonStress {
    static int play(int seed) {
        var g=new Singles(seed%2==0,seed){Difficulty=seed%5,AwayStyle=seed%7};
        g.Brain.Recall(seed%2==0?1:-1,seed%3-1);
        int ticks=0;
        while(g.State!=RallyState.Final && ++ticks<720000){
            if(g.BreakSeconds>0)g.SkipBreak();
            g.SpectateStep((seed+1)%5,(seed+3)%7);
        }
        if(!g.Score.Finished || g.Points!=g.Film.Total || g.Points!=g.AllStats.Rallies ||
           g.TotalA+g.TotalB!=g.Points || g.Score.TotalChancesA<g.Score.GamesA ||
           g.Score.TotalChancesB<g.Score.GamesB)throw new Exception("failed seed "+seed);
        for(int i=0;i<g.Points;i++){
            g.Film.Select(i);
            if(g.Film.Count==0 || g.Film.At(g.Film.Duration).Rally!=g.Film.Current.shots)
                throw new Exception("bad frame "+seed);
        }
        return g.Points;
    }
    static void Main(){
        int n=0;
        for(int i=0;i<35;i++){
            n+=play(i);
            if(i%7==6)Console.WriteLine("matches {0} points {1} retained managed bytes {2}",i+1,n,GC.GetTotalMemory(true));
        }
    }
}
