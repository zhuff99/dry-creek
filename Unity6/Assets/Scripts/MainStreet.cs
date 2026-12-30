using System;
using static DryCreek.Model;

namespace DryCreek
{
    public static class MainStreet
    {
        public static readonly string[] Signs={"SHERIFF","GENERAL STORE","SALOON","CARPENTER","BLACKSMITH"};
        public static readonly string[] Folk={"Ada Finch","Wes Tully","Silas Crane","Tobias Reed"};
        public static readonly string[][] Lines={
            new[]{"So you took on that old ranch by the river.","Amos buys most anything you can grow.","Fence your field, or the coyotes will eat it.","There's no call for that here!"},
            new[]{"A coyote pelt fetches $35 at the store.","Rattlers warn you first. Back off and they will too.","Old Gus pans the creek south of the road. He knows every trail.","Easy now, friend."},
            new[]{"Undertaking is steady work out here.","The saloon opens any day now, they tell me.","You look healthy. A pity.","By all means. I charge by the foot."},
            new[]{"My sister Ruth runs the forge. She'll put a better edge on a tired tool.","Old stumps want iron. The giants out your way want steel.","Hear those coyotes last night? I did.","I've made better than that. Put it away."}
        };
        public static float Door(int i) => (i-2)*7.6f;
        public static int NearestDoor(float x) => Math.Max(0,Math.Min(4,(int)Math.Round(x/7.6f)+2));
        const int Timber=0x874b2c,Dark=0x402936,Trim=0xffce84;
        // Measured from the middle of the street, like everything here. Country puts the town on the map.
        public static Country.Block[] Solids()
        {
            var list=new System.Collections.Generic.List<Country.Block>{new(-4,-5,1.21f,1.21f),new(-15,-4.4f,1.21f,1.21f),new(17.2f,-6.4f,2.05f,1.33f),
                new(HorseModels.LiveryX,HorseModels.LiveryZ,3.98f,2.62f),new(12,-8,2.91f,2.49f),new(-10,-8,2.91f,2.49f)};
            foreach(float x in Rails) list.Add(new(x,RailZ,.98f,.2f));
            for(int i=0;i<5;i++) list.Add(new(Door(i),6.5f,3.4f,2.79f));
            foreach(int s in new[]{-1,1}) list.Add(new(s*19.43f,1.47f,.31f,.31f));
            return list.ToArray();
        }

        // Public hitching rails on the south side of the street.
        public static readonly float[] Rails={-9.2f,10.6f};
        public const float RailZ=-2.7f;

        public static Model Street()
        {
            var m=new Model();
            HorseModels.Livery(m);
            foreach(float x in Rails) HorseModels.Rail(m,x,RailZ);
            Frontier.Sign(m,-19.43f,1.47f,-1);
            Frontier.Sign(m,19.43f,1.47f,1);
            for(int i=0;i<1800;i++)
            {
                float x=m.Rand(-25,25),z=m.Rand(-13,11);
                m.Rock(x,.019f,z,m.Rand(.04f,.32f),.018f,.09f,i%2==0?0xc89257:0xf1c28b,5);
            }
            for(int i=0;i<112;i++) m.Box(-19.98f+i*.36f,.061f,3.03f,.349f,.118f,1.91f,i%3==0?0xc5874c:0xd99a59);
            for(int i=0;i<5;i++)
            {
                m.offset=P(Door(i),0,6.6f);
                int color=new[]{0x93714e,0x357170,0xa74133,0xac6935,0x555767}[i];
                float h=i==2?5.63f:4.55f;
                m.Box(0,1.83f,0,6.43f,3.66f,5.21f,Timber);
                m.Box(0,h/2,-2.53f,6.52f,h,.33f,color);
                m.Box(0,h,-2.53f,6.91f,.19f,.63f,Trim);
                m.Box(0,1.19f,-2.76f,1.29f,2.42f,.21f,Dark);
                m.Box(0,1.16f,-2.9f,1.09f,2.26f,.124f,Timber);
                m.Box(0,1.74f,-2.986f,.771f,.722f,.057f,0xffce77);
                m.Rock(.356f,1.053f,-3.04f,.074f,.073f,.065f,Trim);
                for(int s=-1;s<=1;s+=2)
                {
                    m.Box(3.12f*s,h*.5f,-2.74f,.185f,h,.171f,Trim);
                    m.Box(1.87f*s,1.56f,-2.75f,1.77f,1.7f,.178f,Dark);
                    m.Box(1.87f*s,1.56f,-2.866f,1.57f,1.52f,.089f,0xffca6d);
                    m.Box(1.87f*s,1.56f,-2.954f,.075f,1.52f,.088f,Timber);
                    m.Box(1.87f*s,1.56f,-2.954f,1.57f,.071f,.088f,Timber);
                    m.Box(s*2.96f,1.51f,-4.12f,.159f,2.91f,.154f,Timber);
                    m.Box(s*2.71f,2.55f,-4.12f,.91f,.095f,.129f,Trim,0,0,-s*45);
                }
                m.Box(0,2.996f,-3.527f,6.73f,.125f,1.855f,Timber,-9);
                m.Box(0,2.867f,-4.429f,6.779f,.134f,.15f,Trim);
                m.Box(0,3.813f,-2.76f,5.69f,.978f,.228f,Dark);
                if(i==2)
                {
                    m.Box(0,4.949f,-2.754f,.686f,.686f,.169f,Trim,0,0,45);
                    m.Box(0,4.949f,-2.851f,.364f,.364f,.165f,Timber,0,0,45);
                }
            }
            m.offset=default;
            // Lamps along the boardwalk.
            for(int i=0;i<4;i++)
            {
                float x=Door(i)+3.8f;
                m.Post(x,1.72f,0,2.35f,.07f,Dark,8); m.Post(x,1.72f,2.35f,.05f,.15f,Dark,8); m.Post(x,1.72f,2.4f,.3f,.105f,0xffda82,8); m.Post(x,1.72f,2.7f,.12f,.17f,Dark,8,.2f);
            }
            foreach(int x in new[]{-10,12})
            {
                m.Box(x,1.426f,-8,5.16f,2.85f,4,Timber);
                m.Box(x,1.06f,-5.92f,1.15f,2.12f,.14f,Dark);
                for(int s=-1;s<=1;s+=2)
                {
                    m.Box(x+s*1.4f,3.351f,-8,3.1f,.235f,4.7f,0xab4933,0,0,-21*s);
                    m.Box(x+s*1.51f,1.663f,-5.94f,.98f,.94f,.096f,Trim);
                }
            }
            for(int i=-1;i<=1;i+=2)
            for(int j=-1;j<=1;j+=2)
            {
                m.Box(-15+i*.8f,1.56f,-4.4f+j*.8f,.151f,3.2f,.15f,Timber);
                m.Rod(P(17.2f+i*1.25f,.58f,-6.4f+j),P(17.2f+i*1.25f,.58f,-6.4f+j*1.2f),.558f,.558f,Dark,12);
                m.Rod(P(17.2f+i*1.25f,.58f,-6.4f+j*1.19f),P(17.2f+i*1.25f,.58f,-6.4f+j*1.22f),.43f,.43f,0x9a5a36,12);
                m.Rod(P(17.2f+i*1.25f,.58f,-6.4f+j*1.2f),P(17.2f+i*1.25f,.58f,-6.4f+j*1.25f),.13f,.13f,Dark,12);
            }
            m.Post(-15,-4.4f,3.07f,2.45f,1.26f,Timber,16);
            for(int i=0;i<3;i++) m.Post(-15,-4.4f,3.2f+i*1.008f,.112f,1.291f,Dark,16);
            m.Post(-15,-4.4f,5.521f,.72f,1.48f,0x923927,16,0);
            m.Box(17.2f,.86f,-6.4f,3.68f,.48f,1.98f,Timber);
            for(int i=-1;i<=1;i++) m.Box(17.2f+i,.0f+1.43f,-6.4f,.964f,.74f,1.467f,0xd49a42);
            return m;
        }

        public static Model Person(int i)
        {
            var m=FarmModels.Body();
            for(int t=0;t<m.colors.Count;t++)
            {
                if(m.colors[t]==0x297d86) m.colors[t]=new[]{0x973644,0x476858,0x2e384d,0x734133,0x486786,0x834026,0x8c3f2f}[i];
                if(m.colors[t]==0xffbd55 && i!=1 && i!=6) m.colors[t]=i==2?Dark:Timber;
            }
            for(int s=-1;s<=1;s+=2)
            {
                m.Post(s*.125f,0,0,.579f,.109f,Dark,7);
                m.Post(s*.319f,0,.551f,.433f,.093f,0xd08b5b,7);
            }
            if(i==0) m.Post(0,0,.111f,.479f,.493f,0x833044,12,.56f);
            // A leather apron.
            if(i==6) { m.Box(0,.82f,-.235f,.40f,.62f,.05f,0x6b4632); m.Box(0,.50f,-.245f,.46f,.34f,.05f,0x5a392a); m.Box(0,.93f,-.268f,.22f,.13f,.03f,0x7d5540); }
            if(i==2) m.Post(0,0,1.6f,.471f,.301f,Dark,12);
            return m;
        }
    }
}
