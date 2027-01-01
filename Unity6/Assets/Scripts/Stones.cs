using System;
using V = System.Numerics.Vector3;
using Spot2 = System.Numerics.Vector2;
using static DryCreek.Model;

namespace DryCreek
{
    // Rock. One formula shapes each stone and each butte. It draws them, and it also says how high they stand at any
    // point, so what you see is what you bump into, climb on and shoot.
    public static class Stones
    {
        // A stone is a lump cut by planes. The higher the power, the sharper the edges between the cuts.
        sealed class Cut { public V[] n; public float power; }
        public const int Chunky=0,Flat=8,Shard=14,Worn=18,Kinds=24;
        static readonly Cut[] cuts=Chisel();

        static Cut[] Chisel()
        {
            var all=new Cut[Kinds];
            for(int k=0;k<Kinds;k++)
            {
                var rng=new Random(900+k*17); float R(float a,float b) => a+(b-a)*(float)rng.NextDouble();
                bool flat=k>=Flat && k<Shard,shard=k>=Shard && k<Worn,worn=k>=Worn;
                int n=worn?18:shard?12:14; var list=new V[n+2];
                for(int i=0;i<n;i++)
                {
                    float up=1-(i+.5f)*2/n,a=i*2.39996f+R(-.45f,.45f); up=Clay.Clamp(up+R(-.16f,.16f),-.97f,.97f);
                    if(flat && up>0) up*=.42f;
                    if(shard) up*=.72f;
                    float s=(float)Math.Sqrt(1-up*up); V d=V.Normalize(P(s*(float)Math.Cos(a),up,s*(float)Math.Sin(a)));
                    list[i]=d/(worn?R(.88f,1):R(.74f,1));
                }
                // The top: level on a ledge, slanting on a shard.
                list[n]=V.Normalize(flat?P(R(-.05f,.05f),1,R(-.05f,.05f)):shard?P(R(-.7f,.7f),1,R(-.4f,.4f)):P(R(-.3f,.3f),1,R(-.3f,.3f)))/(flat?.80f:shard?.92f:R(.8f,.95f));
                list[n+1]=P(0,-1.1f,0);
                all[k]=new Cut{n=list,power=worn?7:flat?20:15};
            }
            return all;
        }
        // 1 on the surface, less inside. It grows evenly outward, so the surface in any direction is 1 over this.
        static float Reach(Cut c,V p,out V slope)
        {
            float sum=0; slope=default;
            foreach(var n in c.n) { float d=V.Dot(p,n); if(d<=0) continue; float q=(float)Math.Pow(d,c.power-1); sum+=q*d; slope+=n*q; }
            return sum<=0?0:(float)Math.Pow(sum,1/c.power);
        }

        // One stone where it lies. Y is the height of its middle.
        public readonly struct Set
        {
            public readonly float x,y,z,w,h,d,turn; public readonly int kind,tone;
            public Set(float x,float y,float z,float w,float h,float d,float turn,int kind,int tone) { this.x=x; this.y=y; this.z=z; this.w=w; this.h=h; this.d=d; this.turn=turn; this.kind=kind; this.tone=tone; }
            public float Wide => Math.Max(w,d)*1.12f;

            // Its height at a point, or nothing where it doesn't reach.
            public float Top(float a,float b)
            {
                a-=x; b-=z; if(a*a+b*b>Wide*Wide*1.2f) return float.MinValue;
                float c=(float)Math.Cos(turn),s=(float)Math.Sin(turn);
                if(Kits.Real) { float up_=Kits.Height(Kits.Cut(kind),(a*c+b*s)/(w*Kits.Fill),(b*c-a*s)/(d*Kits.Fill)); return up_<-1.5f?float.MinValue:y+up_*h*Kits.Fill; }
                V p=P((a*c+b*s)/w,0,(b*c-a*s)/d);
                var cut=cuts[kind]; float up=1.3f;
                for(;up>-.6f;up-=.12f) { p.Y=up; if(Reach(cut,p,out _)<1) break; }
                if(up<=-.6f) return float.MinValue;
                float lo=up,hi=up+.12f;
                for(int i=0;i<6;i++) { p.Y=(lo+hi)*.5f; if(Reach(cut,p,out _)<1) lo=p.Y; else hi=p.Y; }
                return y+lo*h;
            }
        }

        // Unit balls of evenly spread triangles, coarse to fine.
        static readonly (V[] at,int[] tri)[] balls=Balls();
        static (V[],int[])[] Balls()
        {
            float g=1.618034f; var at=new System.Collections.Generic.List<V>{P(-1,g,0),P(1,g,0),P(-1,-g,0),P(1,-g,0),P(0,-1,g),P(0,1,g),P(0,-1,-g),P(0,1,-g),P(g,0,-1),P(g,0,1),P(-g,0,-1),P(-g,0,1)};
            for(int i=0;i<12;i++) at[i]=V.Normalize(at[i]);
            var tri=new System.Collections.Generic.List<int>{0,11,5,0,5,1,0,1,7,0,7,10,0,10,11,1,5,9,5,11,4,11,10,2,10,7,6,7,1,8,3,9,4,3,4,2,3,2,6,3,6,8,3,8,9,4,9,5,2,4,11,6,2,10,8,6,7,9,8,1};
            var all=new (V[],int[])[4]; all[0]=(at.ToArray(),tri.ToArray());
            for(int k=1;k<4;k++)
            {
                var mid=new System.Collections.Generic.Dictionary<long,int>(); var next=new System.Collections.Generic.List<int>();
                int Mid(int a,int b) { long key=a<b?(long)a<<32|(uint)b:(long)b<<32|(uint)a; if(mid.TryGetValue(key,out int m)) return m; at.Add(V.Normalize(at[a]+at[b])); return mid[key]=at.Count-1; }
                for(int i=0;i<tri.Count;i+=3)
                {
                    int a=tri[i],b=tri[i+1],c=tri[i+2],x=Mid(a,b),y=Mid(b,c),z=Mid(c,a);
                    next.AddRange(new[]{a,x,z,x,b,y,z,y,c,x,y,z});
                }
                tri=next; all[k]=(at.ToArray(),tri.ToArray());
            }
            return all;
        }

        public static void Draw(Model m,Set s,int fine=-1)
        {
            if(Kits.Real) { m.Put(Kits.Cut(s.kind),P(s.x,s.y,s.z),s.turn,P(s.w,s.h,s.d)*Kits.Fill,s.tone); return; }
            float size=Math.Max(s.w,Math.Max(s.h,s.d)); if(fine<0) fine=size>1.05f?3:size>.24f?2:1;
            var (at,tri)=balls[fine]; var cut=cuts[s.kind]; float c=(float)Math.Cos(s.turn),q=(float)Math.Sin(s.turn);
            var p=new V[at.Length]; var n=new V[at.Length]; V scale=P(s.w,s.h,s.d),mid=P(s.x,s.y,s.z);
            V Spin(V v) => P(v.X*c-v.Z*q,v.Y,v.X*q+v.Z*c);
            for(int i=0;i<at.Length;i++) { float r=Reach(cut,at[i],out var slope); p[i]=mid+Spin(at[i]/r*scale); n[i]=V.Normalize(Spin(slope/scale)); }
            m.Part();
            for(int i=0;i<tri.Length;i+=3)
            {
                int a=tri[i],b=tri[i+1],e=tri[i+2];
                // Nobody sees the underside.
                if(at[a].Y+at[b].Y+at[e].Y<-2.35f && size>.3f) continue;
                m.Stone(p[a],p[b],p[e],n[a],n[b],n[e],s.tone);
            }
        }
        // A smooth little ball for berries and blossoms, a fraction of the cost of Model.Ball.
        public static void Bead(Model m,V at,float w,float h,int color)
        {
            var (p,tri)=balls[0]; m.Part(); V size=P(w,h,w);
            for(int i=0;i<tri.Length;i+=3) m.Skin(at+p[tri[i]]*size,at+p[tri[i+1]]*size,at+p[tri[i+2]]*size,p[tri[i]],p[tri[i+1]],p[tri[i+2]],color);
        }
        // A loose stone, by its half sizes.
        public static void Lay(Model m,float x,float y,float z,float w,float h,float d,int tone,int kind=-1,float turn=0)
        {
            if(kind<0) { kind=(int)(RanchLand.Noise((int)Math.Round(x*37),(int)Math.Round(z*37),(int)Math.Round(y*11)+5)*Shard); turn+=x*5+z*3; }
            Draw(m,new Set(x,y,z,w,h,d,turn,kind,tone));
        }

        // What lies at one spot in the country: a big stone, and smaller ones that came off it.
        public static Set[] Pile(float x,float z,float size,bool red,Func<float,float,float> land)
        {
            float N(int i) => RanchLand.Noise((int)Math.Round(x*13)+i*7,(int)Math.Round(z*13)-i*3,97);
            int n=size<.42f?1+(int)(N(0)*3):2+(int)(N(0)*3.4f); var all=new Set[n];
            for(int i=0;i<n;i++)
            {
                float s=size*(i==0?1:.24f+.38f*N(i*9+1)),a=N(i*9+2)*6.28f,r=i==0?0:size*(.78f+.42f*N(i*9+3));
                float px=x+r*(float)Math.Cos(a),pz=z+r*(float)Math.Sin(a),pick=N(i*9+4);
                int kind=red?pick<.45f?Flat+(int)(pick*13):Chunky+(int)(pick*7.9f):pick<.5f?Worn+(int)(pick*11.9f):pick<.72f?Flat+(int)((pick-.5f)*27):Chunky+(int)(pick*7.9f);
                bool flat=kind>=Flat && kind<Shard;
                float w=s*(.88f+.34f*N(i*9+5))*(flat?1.16f:1),h=s*(flat?.52f+.3f*N(i*9+6):.62f+.36f*N(i*9+6)),d=s*(.76f+.3f*N(i*9+7));
                int tone=red?Mix(0xa8573a,0xd08a55,N(i*9+8)):Mix(0x81766f,0xaa9c8b,N(i*9+8));
                float low=Math.Min(land(px,pz),Math.Min(Math.Min(land(px-w*.6f,pz),land(px+w*.6f,pz)),Math.Min(land(px,pz-d*.6f),land(px,pz+d*.6f))));
                all[i]=new Set(px,low+h*.36f,pz,w,h,d,N(i*9)*6.28f,kind,tone);
            }
            return all;
        }

        // How far real cliffs stand in and out, measured from the scans they wear: a split and streaked face, and a blocky one.
        static readonly byte[][] relief=Array.ConvertAll(new[]
        {
            "k2NDKgstguPg2eXOd4aLkp6jpa2vrKqflI2Fcn+Fj6Cir7bZ5ejjzLWqpJuXjYV8bVQ/RGGAmrm0tai49uvPspp1ZD4bK3zi8PX51ISSm52orbK6w76vnY1/fnWBgo6oqba/397f3NHDuqygm5GLcmFCITtjgparppmYtePSubGYgn5KCC522vn/+ceNnqmnpLfP09TKtKSQfHh8h42TrKq1v9rm5+bh0beakpB9cVxJNA8+bISGi4l5hLHLw7+2lIeTOAAvdsr+//Cve6S7vLjH2NjWyrmoloJ3hI+VlrCnsL/U4uriyqaPi5R/bFxNNzUfMW9caWRUXH+0xMG6ro6CnjsAK3y72cCzkVeKutTU1tna18u9rJ2Pg4aVl5Sqo5251uDi0Ludoq6nhWlYSjosFip0dFdNSGCDrLClnpaGe5ZIACqTwcKqn39Yb7Do8OnRx8a6u7OqnZ6RmZORo6egueTt4drNxb+6pIRoVkM9LRAncZh6c3mbpZ+TjomMknR1TQg4lLC3opd5ZGip3dzWyL61vr7Ewr66oZqMiaevsbXe9+Pn2M3Ku6OGaFlBNyoQH2rDuqy63tK2iIJ9jZ5iYUogOXqenaKagHFnpdPt79zMvcvNzs3OwKudh3uls7G40e7n8OfY08ClkG5gSkAtGBtm1Ork6P/w1q/I4sqXWldMJz1olYmfood/aKrv///+6dXN0tbg3sasmIaAp6yqr8ja4e/ezc3Grp5/Z1BDMiQcY8vx9/v//+vd/v/omWZVUlE9W42Mn6GIgWmu/////+3Y0tfg4NW9spmJj52foqzL2OP05NPT1ryljG9XOicHGmO++f////v////92bOJbmRXQVuFnaSgiIJ3rv/////42tDD2+PgsZ+aiZCVm5ikzNzj8fDi3di+p41+Y0QiABZorvT/8e/z+fr24cSvnXRJRENWhaCkno+Dd6////X089rEt73OyKuclIGGlZmXptPj2cHT7unVw6aPh29fMwAPcK/Nubzg+v/55t7AtaWQZ0c1Y3mSnpiIg3Wl5end1NbQv7i4wcGrmJWFfZmel6XN797HqcvqzsGRd29lWzQAEIC+xbK75/b//+Dlz72vnmIkMGB/jZGRhYl9qMbJxsTIyruyuLe7tpeFiH+grp+aufPq1rCiy8jDhGdbU19NGxeIrruju+7w///h4NrLw6paFTNofX1+e3iCf6W0tcG+vb2tpaKgpqiTb3yBnrmvnrPo8+C/qrrCuIxrZFFdVS4ccZajm8f28f//5tvc18KWclA0b15hcXdvb2+YpayvqqWnoJyRjpCUim93g5a4vLCq0PPvzbu6xb+minddU1YwJmuLk4zR/fP269Lh5q+Ri3thOHlzX215b2xkjpWUlpiYnKKmnZKNiY11e4iPqbS4sMHp2Nfh0r3OwqaHalNSQzhSf5GNzOjjxLC14NKxpauIakduhm91e21wYoCKkJyipKuvrKuilo2IdXuGiqGhrbPX7tfFzsu5sLOejnlraWNDWXWYnM3Z5MGfttbIy8S3iXE5ZZB0cnZnbnCJmpynrbG3wsGxoY+BfnZ+g4mlqLS75fLpybWsp6KfjIOAZk1DOlZypKzJx7yflsji1NPOuoh6PmyUdHBzZWqBk6mnpa/N0tXNt6iTgHh6g46PqquyvN7p6dm7r6Sem5GGgXJfTChnbZGvt7uumKva6ebf07mFfEp5kXd1dWlmep68vLnB19nWzryrmYd4f42WlK2prLzV2t7YxLuypKCXjodwXzwdXXGEsaikm5DB5O3w1MepbFRFhJKGeXVtaVefxNLS1djb2M6/r56QgX2QmpampZux2OXm5NjKppaZlIF+XjooGF95gJaNiHuPxNvr6N7MqGQ0RZifl4R3cnBimsXf7OnNxcK6ta6djIx6h5+doKecruP079y6nIKAh4uCfWVZWR5iaFl5XVxtmMze8e/t3cKBPU+pqKSLe3N1bIiou7y4oqCZq6iqmpKZfH+lq7Czq6TI8Mu3loKUlpCOjYZ5bmY4bXZbUz5GaJnU3ebt3e/VpDVfrrOzkIJ4enV3jJONhYJ/eZ2dmYySloOOra+1uLiuqLaytKqjsqujoZaMfnVrSV+HbltNXHqf3uDNuq/Z1ql3dZuqt5mIgoF3e5CYk5OQinx4hJyUkZqKmK2lsLC1t7/DwsK5ucG0q6eblIR8cUhSlYJqWm+Kod3q1ramscScd32Klq2bkY2MfoSOkpKhmpKCfKW6rZydkJ2nmqust73DxsbLycLJv7WjmJWIg3lKUKScf2mAlZbW9uPGtK25iFEsjImloJqXl4aSoqOcnpmVjqutwLSim5Ceo52ts7i/w8TJz9G9v8jCnaCajYJ8WWOrsJN6g4mYyvXt0sa/rnk6AH5+mqSloKSUnrG0s7Ksn5SpraW4qa+VlpyXqrK7wcXHy9DRrp+fwY6MkXxzbUloqL2gjYuZorjl9N/g269oEwCCe4alrquun6m8v8C/sqWbpKeUtbO1l4+MlKqyu8HFzc3IvaaYiIN4dHBkX0kvb6fGqp6VnKmx2+HRw8SlVT8AhG59qbS5u6u0vb7Dzb6wqaKnnqrIx6Cak5ClsbrAw8/JvbmsnJOJf315c25RMXSmzbOvlZqsyO/mzcCvmDsAAJB4g5+2v826tbjB0tbHvrCmoaDA3r6hpp+TpLLBycvOycO5sKKZj4OCgXd0YjqFrc25u6apsM/s8tvLtJtAAACAioeSq77Wwr7AztfTxLqxpqSkxtKzn6mkmrbF2NzWz8Kyn6SinJeJhYR6d2ZFlcjQt8e+vLXN4eji0MSmTQAAiI+Rj6Kz08XNzNXf0MCyq5mVorm5sqCkn5y8zN3f4dW7ppCZnZ+Yk4KCeXFQFYjAzr3Z3NrAyNXe3eDPn00AAIaLm5CcpL+6yMvc3cW1nY59jJ65rKOboJqXvdHj5ufmwK+KhYiUjIR4f21iUg5pr8zD4vLuzMrm6OfDnoFTAACAiKmamZunpMPF3ta+r6GGgHORoJublZyQlcfQ5+fn472lfG5iYmBgY25xZ1QvUq/BwN7/9tnO8PXgqYWCWAAAgYipm5qdnZPCwtTIsaahf29fU1V3iYmUkYexvtzi2sCvj3NnX1dVVllXYVtPMEyetLrc//rnwdXXt6aUf04AHm15jo5+qa2cwb7Gvq2km4hlS0pSXXR/iY51b3+l3NG9tYBxbWhiXFpbW2NbQyFKWIqYzP///MixsKulk35NADB0e3lrUYi6qru4urm0qpqKfkRERkVbeX58YGNnkNfOnYl+e3Zyb2hmY2FnYlINS11kaL7////IsaKglZOHWwM4YGVpWCkuqa+1rK2usqSOenpVPTIzaIKKgm5wc5bSyKGTjYqCe3ZwamplaGdkI1l6bVap///1pJORipuXkH0VNV5iXTIADG19v7Glqr24oox/b1g/NXqGjoV3eXuMtMero5yXj4h/dm1rZ2loZTVjinhdhP//24+tr52bl5GXNjhfXVgAAAI1Q8rLx7vQxrOfjXpkTUOAh42CfX1nh7HEurGpoJeQh3x2a2dkZWA3a5V/ZV/MkIWou7qpo56Uk1BQaltMAAAABirNysbA08Wxn4+BbVVQg4iNf36Iboy9xMO7sqedlY1+e3VpbGphO3Odf1dcP1J1sKy3sLOkkYReaHFUPw0AAAAs08vBw8zBrJ6RgW5bWYSFj4eAi4CKvMXDvrOqopmPgXx3bG1rVDt8oo9+gXBwhK2kobXAsZh/Z2xqUCUAAAAAHs7Nx8zJwqyjmod/moCOh4yLgo2Mjbe5urqwqKCXjHZpXlFKRRE5jLGvtbCYjZKkpaC107SjhVdfZ1UfAAAAAAK9zc/Xw8vKxq6XjqyJgomJiIaQjJG3taehmZiVkIt2altRQzsRR6/PxtDMvbOno56i0cynqJE6MF9dKAAAAAAEwN3t4sjHyMO8r8WzkH6Ql46Ml5OTs76zqqWfmJGIfHFnWUpDEkiy19DXzsG2qaags9e/qKmXLBBOVTQAAAAAGMr6+vji0c3l+/Dav59+lKmckpucnbbBvLSrpp+VhntzbV9PRwNLu97Y2sq9tK2bm7W+sKGnmS8CTEUqAAAAAEXU////+t3T+///6s2tipa6raKmnp2zura3raiimY2CfnhrX00FT8Dc4tTAsJ6WhJO1s6KZo6AxAE9KJgAAAABt3/////7m0fb///PQsJWdyrilp6Ocpr+6tqylpKCXioR+c2ZIAEjA1uHRt6qRhXWNqamQj5ieLQAeVyQAAAAAd+X/////2NPn9+zPuqqdpdLDsbOto6XCwL25squopZmPi3hZOAA9vs7Zwa+nlntyaXR5eYCMlTYAAF4qAAAAAH3k////8sTIzt/Pvrerm6fg1riwrKqswsC9urWur66pm5B4VG5YO8DIzbWqnpZwX0RKUVlvg4E8AABiOAAAFRB54v////3Qvb7JyMW/qIuj6ei9uLeytsTCvrmzqq6up52NbVN/hE7Bw8C0rp+XhldHT09IbYaASgAATTwGBi8thuL4////78u0vsG/tKCLme38zsTCvL/FxL64saumnJiVi31yhYtexMi1t7Kfi4BtPDg2VX2KglYAADs+BwswL4/f9P////zksbW4taudio/j/97Oy8LGw7+8trCqnpuUkp6jnZSLXcPLpqmym4Z4b1pGLWJ/h4tpAAA2QA8eMjKU2O35///878W7xsiyn42M0urm0tHGy8i/r6GvsarEvKWtoK2ejmDF6Ly90bypk4JsVTpvf4eBZgAAJjwbJTg6ptrp8vj++O7Z1tTMuq6Zkr7U29/b1fLfy72imqmvxMGxp5CVjoJYzvjJxdC8q5WJdl9Gdn+Fc2AHACZALjRRW7rz+v///+jdzN7i3KiempCtvMjS19v/9c+9sZKUm7C5s6WQhX59XNT/5tbUvqyaj3xlTX+DfXlfMEQ9YlxWcHHG/fzw9/HZxrrC0MWinJGClaessMHX5ebOuKydl4+ds6+klI19d1XR////8drEraCAf2+DeXRvUEh0doZ8dnx1t+nm29TVzr25ucS9p5iSgoOjop2u0eDIvaSXip2irbKuo5mVhH5WyP//4+nj2cavj6CWdmZdWiREfmV6aGl+fbPHyMbFyMm2s7i3vLKQhYSDqaydnMXu2siyo5WZpr+6raKWlYyETLXdvLjj7N/JsaW3nn9eTj8HUpNoWUZKc4Gts7fBvb28qKehoKeniHB9g6i4rJy86+nZwczKuLPLvKmYi4qHeU6fuJWs3uPVyNTQx6mMZl9EEkyNhmtncIR3n6Wurqmlp56bkI6Qk4VteoSfubutrtfx58vDx72ur6mVin98dmJKepmZttLh18vs7ta1kl5ELgk2h7uln7OreJKUlJaYmJ2jp5qRjYqLcn+Ilqq2trDL6/DcwbCnpqCXhYF1XkhBTFeQo77Ewq279/nnvg==",
            "Ig1YYmF7m66zt7zFxretrrGlho6gu7yRZ3N2JgAaKC03TGuSoo92Ql5uVQ4AR4LM6+Hf2s27sbCwoW4MipeZfDZJUmOCgoOSnqKsx8q6srCun4qZpbq+j4aDay8AKEhQXWdviqq3lnx+f4yafnS/6trW2s2+rqWkophweZ64rHJ/gYuZvuWYjJWnr7ixp6yxrZiGlqS3p42LYTwbAiZDW3J9gZSljH5tYVNWhLCdtLSkppyOkIaBeGZ+iI2durmLhpSorru7lomImrG7uKiXk5B8eYKDjYN9j2pQLChGWWN0bm55eGhrZ1I3K1eZlYeEc3hhcXp2dF1/k46Imq+heqO+vsGxnZmHfYusvLeig2tucICMioOAfIBaY1FXbnh1bmpta2djU1VMNTFIi4iFiJGYdIGDgoF6kZOMfnt6UXDe2drYybifhXN7n7y7q4t2Z3eGlZWLeHx1dnlxd4KAdm97enBmYFlJREI8RoKFpa+tnJGJh4aIcYeHeGtgRiO34Ojo39PCpYt6d5Kzsp6JgoOKk52noJ2blJCHgImGgHl0h4R4a15WSjszNUF3mbOzt5adjoKCiYuPiVhWVj5BuO7x7OHVxKqPeXOMqbKekI6Rkaaztq+moJ6ako6TiIF3e5KRhHlsYFM/JSVhztfS08e2pY15dH6KmZV+dVpEXOz/8evf08SokHp4k6ixoJaVmZirvL60qqWjpaOemH99Z4mXl5CHemxcQDE2cOHg4+HWx7GSf3N1lKKhl4FfR3X///rq28+8opB+hp+tqp+Yl5udorzCurGrq6qnl3tvamuEj5eRiYByZEJMSafg7O7m2s22mIJxb4Gio5eBW0OT///66NDEtqeYi56sqZ+Yk5ONlZ3Bwbq0rKuqn39fYXRwhJOXin50b2RKWk7P//Pv5dnLuJiCbWpxnKGVf1cxgejt+ujTuaqjkpShnYVzaFdkjqiwwMG5saqej3tbWWd1dIGBgHpxaWFUUFhY7f/97+PVybCUg29mapGfln5TIgtok97dyraciW1KNh4GAABRoKehsLSulH5rZGduWldjbnRlXl1jaF5SSklLbuv//fHdzcKsnodzdGWBmZR/UT4hOGiPqravcgAAAAAACBNvoqakpaKhOi00OlZmbGNSXGdtR0ZCT1RERkU9PGrl/f3x3b+1qp+MgYNka4qJeExmT1xxhZ+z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"
        },Convert.FromBase64String);
        // From 0 deep in a crack to 1. The scans repeat every whole number.
        public static float Depth(int which,float u,float v)
        {
            var d=relief[which]; float a=u*64-.5f,b=v*64-.5f; int i=(int)Math.Floor(a),j=(int)Math.Floor(b); a-=i; b-=j;
            float At(int x,int y) => d[(y&63)*64+(x&63)];
            return ((At(i,j)*(1-a)+At(i+1,j)*a)*(1-b)+(At(i,j+1)*(1-a)+At(i+1,j+1)*a)*b)/255;
        }

        // A butte: a slope of fallen rock, then cliffs that have split into columns, with a ledge or two and a cap of harder stone.
        public sealed class Butte
        {
            public readonly float x,z,r,h,foot; readonly int seed,columns; readonly float turn,squash; readonly bool spire;
            readonly float[] edge; readonly float[] set,rise; readonly float reach;
            readonly bool blocks; readonly int wraps; readonly float tile,cut,du,dv,ledge,deep,ledge2,heap;
            public Butte(float x,float z,float r,float h,int seed,float foot)
            {
                this.x=x; this.z=z; this.r=r; this.h=h; this.seed=seed; this.foot=foot; spire=h>r*2.4f;
                float N(int i,int k) => RanchLand.Noise(i,seed*5+k,171);
                turn=N(1,0)*6.28f; squash=.72f+.36f*N(2,0); columns=(spire?4:5)+(int)Math.Min(9,r*.8f);
                edge=new float[columns+1]; for(int i=0;i<=columns;i++) edge[i]=(i+(i==0 || i==columns?0:(N(i,1)-.5f)*.72f))/columns;
                set=new float[columns]; rise=new float[columns];
                for(int i=0;i<columns;i++) { set[i]=(N(i,2)-.5f)*.25f; rise[i]=(N(i,3)-.5f)*.17f; }
                for(int i=0;i<48;i++) reach=Math.Max(reach,Skirt(i/48f)*1.5f+Apron);
                // The scan goes around a whole number of times, at close to its own size.
                blocks=N(3,0)<.38f; float round=0,size=blocks?8.1f:12.6f; V last=default; for(int i=0;i<=48;i++) { double a=i/24.0*Math.PI; float w=Skirt(i/48f); V p=P(w*(float)Math.Cos(a),0,w*(float)Math.Sin(a)); if(i>0) round+=(p-last).Length(); last=p; }
                wraps=Math.Max(1,(int)Math.Round(round/size)); tile=Math.Min(size*1.15f,round/wraps); cut=Math.Min(tile*(blocks?.095f:.11f),r*.20f); du=N(4,0); dv=N(5,0);
                heap=Math.Max(.05f,Math.Min(.30f,.36f*r/h)); // Broken stone won't lie steeper than this.
                ledge=.52f+.30f*N(6,0); deep=N(7,0)<.3f?.02f:.05f+.10f*N(7,0); ledge2=N(8,0)<.5f?.40f+.1f*N(9,0):2;
            }
            public float Reach => reach;
            // Where the land falls away below its foot, loose stone carries on down the hill, this far at most.
            const float Apron=2.2f,Steep=.8f;
            // The outline of the whole thing from above.
            float Skirt(float u)
            {
                double a=u*2*Math.PI+turn; float bend=.11f*(float)Math.Sin(a*2+seed)+.08f*(float)Math.Sin(a*3+seed*2.3f)+.045f*(float)Math.Sin(a*5+seed*4.1f);
                double c=Math.Cos(u*2*Math.PI),s=Math.Sin(u*2*Math.PI); return r*(1+bend)*(float)(1/Math.Sqrt(c*c+s*s/(squash*squash)));
            }
            // Which column a direction falls in, and how close to the crack beside it. 0 in the crack.
            void Column(float u,out float into,out float up,out float crack)
            {
                int i=0; while(i<columns-1 && u>=edge[i+1]) i++;
                float t=(u-edge[i])/(edge[i+1]-edge[i]),near=Math.Min(t,1-t); int j=(t<.5f?i+columns-1:i+1)%columns;
                float mix=.5f-.5f*Country.Ease(0,.045f,near); crack=Country.Ease(0,.085f,near);
                into=set[i]+(set[j]-set[i])*mix; up=rise[i]+(rise[j]-rise[i])*mix;
            }
            // How wide it is at a height from 0 to 1, as a share of its outline, and how much of that is standing cliff.
            float Wide(float u,float t,out float stand)
            {
                Column(u,out float into,out float up,out float crack);
                float v=t-up*.45f*Country.Ease(heap,.6f,t);
                float skirt=1.46f-.44f*(float)Math.Pow(Clay.Clamp(v/heap,0,1),.80f); // Shallow at the foot, steep under the cliff.
                stand=Country.Ease(heap*(.62f+.42f*Country.Drift(u*columns*1.3f+seed,3,91)),heap+.035f,v);
                float cliff=.99f-.05f*Country.Ease(.31f,.9f,v)-deep*Country.Ease(ledge,ledge+.022f,v)-.055f*Country.Ease(ledge2,ledge2+.02f,v)-.05f*Country.Ease(.835f,.85f,v)+.035f*Country.Ease(.885f,.90f,v);
                cliff+=into*(1-.35f*Country.Ease(ledge-.02f,ledge+.03f,v))-.075f*(1-crack); if(spire) cliff*=1-.24f*Country.Ease(.3f,1,t);
                float edgeRound=1-.07f*Country.Ease(.975f,1.0f,t)*Country.Ease(.975f,1.0f,t);
                // Gullies washed down the loose skirt.
                float gully=.10f*(Country.Drift(u*columns*3+seed*3,2.5f,89)-.5f)*Country.Ease(-.05f,heap*.4f,v);
                return (skirt+gully+(cliff-skirt)*stand)*edgeRound;
            }
            Spot2 Lay(float u,float y) => new(u*wraps+du,(y-foot)/tile+dv);
            // The outline at a height, in metres, with everything the scan adds to it.
            float Out(float u,float t,float y,bool bare=false)
            {
                float w=Skirt(u)*Wide(u,t,out float stand); if(bare || stand<=0) return w;
                var at=Lay(u,y); return w+(Depth(blocks?1:0,at.X,at.Y)-.62f)*cut*stand;
            }
            float Lean(float t) => spire?t*t*r*.34f:0;
            float Height(float u,float t) { Column(u,out _,out float up,out _); return foot+h*(t+up*Country.Ease(.55f,1,t)*.55f); }

            V Point(float u,float t,bool bare=false)
            {
                double a=u*2*Math.PI; float y=Height(u,t),w=Out(u,t,y,bare); return P(x+Lean(t)+w*(float)Math.Cos(a),y,z+w*(float)Math.Sin(a));
            }
            // How high it stands at a point, or nothing past its foot.
            public float Top(float a,float b)
            {
                float dx=a-x,dz=b-z; if(dx*dx+dz*dz>reach*reach) return float.MinValue;
                float past=0,pastY=0; const int steps=34;
                for(int i=0;i<=steps;i++)
                {
                    float t=1-i/(float)steps,ex=dx-Lean(t),far=(float)Math.Sqrt(ex*ex+dz*dz),u=(float)(Math.Atan2(dz,ex)/(2*Math.PI)); if(u<0) u+=1;
                    float y=Height(u,t),gap=Out(u,t,y)-far;
                    if(gap>=0) return i==0?y:y+(pastY-y)*gap/Math.Max(1e-4f,gap-past);
                    past=gap; pastY=y;
                }
                return past>-Apron?pastY+past*Steep:float.MinValue;
            }

            public void Draw(Model m,Func<float,float,float> land,bool far=false)
            {
                // Corners crowd in beside every crack, where the shape changes fastest.
                float grain=far?1.7f:Math.Max(.34f,Math.Min(.48f,r*.06f+.16f)); int rows=Math.Max(far?9:16,(int)(h/grain)); var turns=new System.Collections.Generic.List<float>();
                for(int c=0;c<columns;c++)
                {
                    int per=Math.Max(far?3:7,(int)((edge[c+1]-edge[c])*wraps*tile/grain));
                    for(int i=0;i<per;i++) { float q=i/(float)per; turns.Add(edge[c]+(edge[c+1]-edge[c])*(q-.55f*(float)Math.Sin(q*6.2832f)/6.2832f)); }
                }
                int across=turns.Count; var spots=new V[rows+1,across]; var ups=new V[rows+1,across]; var tops=new float[rows+1,across];
                for(int k=0;k<=rows;k++) for(int i=0;i<across;i++)
                {
                    float u=turns[i],t=k/(float)rows; V p=Point(u,t); const float e=.005f;
                    V along=Point((u+e)%1,t,true)-Point((u-e+1)%1,t,true),rise_=Point(u,Math.Min(1,t+e*1.8f),true)-Point(u,Math.Max(0,t-e*1.8f),true);
                    V n=V.Cross(rise_,along); ups[k,i]=n.LengthSquared()<1e-12f?V.UnitY:V.Normalize(n); if(k==rows) ups[k,i]=V.Normalize(ups[k,i]*.35f+V.UnitY);
                    tops[k,i]=p.Y;
                    // The foot follows the land all the way round, dug well in.
                    if(k==0)
                    {
                        V away=P((float)Math.Cos(u*2*Math.PI),0,(float)Math.Sin(u*2*Math.PI)),from=p; float d=.3f;
                        for(;;d+=.38f) { p=from+away*d-V.UnitY*d*Steep; if(p.Y<land(p.X,p.Z)-.45f || d+.38f>Apron) break; }
                        p.Y=Math.Min(p.Y,land(p.X,p.Z)-.8f);
                    }
                    spots[k,i]=p;
                }
                Spot2 At(int k,int i) => Lay(turns[i%across]+(i>=across?1:0),tops[k,i%across]);
                m.Part();
                for(int k=0;k<rows;k++) for(int i=0;i<across;i++)
                {
                    int j=(i+1)%across,tone=k==0?0xc98d5a:0xb96a44;
                    m.Wall(spots[k,i],spots[k+1,i],spots[k+1,j],ups[k,i],ups[k+1,i],ups[k+1,j],At(k,i),At(k+1,i),At(k+1,i+1),blocks,tone);
                    m.Wall(spots[k,i],spots[k+1,j],spots[k,j],ups[k,i],ups[k+1,j],ups[k,j],At(k,i),At(k+1,i+1),At(k,i+1),blocks,tone);
                }
                V mid=default; for(int i=0;i<across;i++) mid+=spots[rows,i]/across; mid.Y+=.02f*h;
                for(int i=0;i<across;i++)
                {
                    int j=(i+1)%across; V a=spots[rows,i],b=spots[rows,j],c=V.Lerp(a,mid,.4f),d=V.Lerp(b,mid,.4f); c.Y+=.010f*h; d.Y+=.010f*h; var o=default(Spot2);
                    void Cap(V p,V q,V s,V np,V ns) => m.Wall(p,q,s,np,V.UnitY,ns,o,o,o,blocks,0xb96a44);
                    Cap(a,c,d,ups[rows,i],V.UnitY); Cap(a,d,b,ups[rows,i],ups[rows,j]); Cap(c,mid,d,V.UnitY,V.UnitY);
                }
            }
            // Blocks that have come down around the foot.
            public Set[] Fallen(Func<float,float,float> land,Func<float,float,bool> clear)
            {
                var all=new System.Collections.Generic.List<Set>(); int n=12+(int)(r*3.6f);
                for(int i=0;i<n;i++)
                {
                    float N(int k) => RanchLand.Noise(i*11+k,seed,176); float u=N(0),out_=1.04f+.50f*N(1),s=.20f+(float)Math.Pow(N(2),3)*(.9f+Math.Min(.9f,r*.07f)); double a=u*2*Math.PI;
                    float w=Skirt(u)*out_,px=x+w*(float)Math.Cos(a),pz=z+w*(float)Math.Sin(a); if(!clear(px,pz)) continue;
                    float y=Math.Max(land(px,pz),Top(px,pz));
                    all.Add(new Set(px,y+s*.18f,pz,s,s*(.6f+.4f*N(3)),s*(.75f+.3f*N(4)),N(5)*6.28f,(int)(N(6)*Shard),i%2==0?0xb56a45:0xcb8a58));
                }
                return all.ToArray();
            }
        }
    }
}
