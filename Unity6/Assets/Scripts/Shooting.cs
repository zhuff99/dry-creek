using UnityEngine;

namespace DryCreek
{
    // Aiming and firing. The crosshair looks out from the camera. The bullet leaves the revolver
    // and flies to whatever the crosshair rests on, so nearby cover still stops it.
    public partial class RanchGame
    {
        enum Sight { Open, Prey, Friend, Barred }
        // Targets are numbered: animals, then pronghorn, then everyone who should never be shot.
        const int Wild=12,Gentle=40;

        float spread=3.5f,trigger,markTime;
        bool filling,markKill;
        Sight sight;
        Vector3 mark,shotLine;
        readonly float[] toppled=new float[Wild];

        Vector3 Barrel => pos+Vector3.up*(Country.Ground(pos.x,pos.z)+view.jump.height+1.276f+view.SaddleLift*.72f);

        void SettleAim(float dt,bool walking)
        {
            float goal=walking?gun.moving:view.braced?gun.steady*.35f:gun.steady;
            float rate=Mathf.Abs(gun.snap-gun.steady)/Mathf.Max(.01f,gun.settle);
            spread=aiming?Mathf.MoveTowards(spread,goal,dt*rate*(view.braced?1.85f:1)):gun.snap;
        }

        void PressTrigger()
        {
            // Pull the hand off the loading gate before the next round goes
            // in. Keep the click through the return to aim, never across menus.
            if(state.loaded>0 && (filling || reload>0))
            {
                filling=false; reload=0; view.StopLoading();
            }
            trigger=.34f;
        }

        void Gun(bool blocked,float dt,bool walking)
        {
            view.Selection(null);
            SettleAim(dt,walking);
            trigger=blocked?0:Mathf.Max(0,trigger-dt);
            if(aiming && !blocked && Input.GetMouseButtonDown(0)) PressTrigger();
            Load();
            if(!aiming) { trigger=0; sight=Sight.Open; return; }
            Aim();
            // A click while the arm is still coming up fires as soon as the barrel is level.
            if(trigger<=0 || cooldown>0 || !view.GunReady) return;
            Fire();
        }

        void Load()
        {
            if(Input.GetKeyDown(KeyCode.R))
            {
                if(state.loaded==6) Tell("The revolver is full.");
                else if(state.reserve==0) Tell("No spare rounds.");
                else filling=!filling;
            }
            if(!filling || reload>0) return;
            if(state.loaded==6 || state.reserve==0) { filling=false; return; }
            state.loaded++; state.reserve--; reload=gun.load; view.Reload(gun.load); Play("Menu8");
        }

        void Fire()
        {
            trigger=0;
            if(state.loaded==0)
            {
                Play("Move2"); cooldown=.25f;
                if(state.reserve>0) filling=true; else Tell("Out of rounds.");
                return;
            }
            if(sight==Sight.Friend) { Tell("Hold your fire."); return; }
            if(InTown) { Tell("Not in town. The sheriff is watching."); return; }
            filling=false; reload=0; view.StopLoading();
            // Shots favor the middle of the ring the crosshair shows.
            float off=spread*Mathf.Sqrt(Random.value)*Random.Range(.55f,1f),turn=Random.value*360;
            Shoot(Quaternion.LookRotation(shotLine)*Quaternion.Euler(0,0,turn)*Quaternion.Euler(off,0,0)*Vector3.forward);
        }

        // Works out what is under the crosshair and turns the rancher toward it.
        void Aim()
        {
            var ray=cam.ScreenPointToRay(Pointer);
            Vector3 from=Barrel;
            int target=-1; float far;
            if(view.Following)
            {
                // Nothing between the camera and the rancher counts.
                float start=Mathf.Max(.2f,Vector3.Dot(from-ray.origin,ray.direction)+.35f);
                var eye=ray.GetPoint(start);
                far=Wall(eye,ray.direction,gun.reach,out _);
                target=Target(eye,ray.direction,far,out float at,out _);
                mark=eye+ray.direction*(target>=0?at:far);
            }
            else
            {
                // From overhead, point at an animal or anywhere on the ground in its direction.
                target=Target(ray.origin,ray.direction,200,out float at,out _);
                float level=from.y-.4f;
                if(target>=0) mark=ray.GetPoint(at);
                else if(new Plane(Vector3.up,-level).Raycast(ray,out float d)) mark=ray.GetPoint(d);
                else mark=from+face*gun.reach;
            }
            shotLine=(mark-from).normalized;
            var ahead=new Vector3(shotLine.x,0,shotLine.z);
            if(ahead.sqrMagnitude>.0001f) face=ahead.normalized;
            view.aimPitch=Mathf.Asin(Mathf.Clamp(shotLine.y,-1,1))*Mathf.Rad2Deg;
            // The barrel sits lower than the eye, so a rail or rock can be in its way alone.
            float clear=Wall(from,shotLine,gun.reach,out _);
            int struck=Target(from,shotLine,clear,out _,out _);
            sight=struck>=Gentle || target>=Gentle?Sight.Friend:struck>=0?Sight.Prey:clear<(mark-from).magnitude-.7f?Sight.Barred:Sight.Open;
        }

        void ShootAt(Vector3 point) => Shoot((point-Barrel).normalized);
        void Shoot(Vector3 line)
        {
            state.loaded--; cooldown=gun.interval; spread=Mathf.Min(gun.snap,spread+gun.recoil); Play("Explosion3");
            var from=Barrel;
            float reach=Wall(from,line,gun.reach,out var stuff);
            int hit=Target(from,line,reach,out float at,out bool head);
            if(hit>=0) reach=at;
            view.Shoot(from+line*reach,hit>=0?hit>=6 && hit<9?4:5:reach<gun.reach-.01f?(int)stuff:-1);
            Spook(); view.Startle(pos); lastLine=line; if(gang!=null && (pos-Camp_((0,0))).sqrMagnitude<80*80) Provoke();
            if(hit>=0 && hit<Gentle) Wound(hit,head?2:1,head);
        }

        void Wound(int hit,int harm,bool head)
        {
            if(hit>=Outlaws) { HurtBandit(hit-Outlaws,harm,head); return; }
            if(hit<3) anger[hit]=6;
            Play("Hit7");
            bool game=hit>=Wild;
            int left=game?view.HurtGame(hit-Wild,harm):life[hit]-=harm;
            markTime=.22f; markKill=left<=0;
            if(left>0) return;
            Vector3 at=game?view.GameAt(hit-Wild):animals[hit].position;
            if(!game)
            {
                life[hit]=0;
                if(hit>=6 && hit<9) { animals[hit].gameObject.SetActive(false); Tell("Bottle smashed!"); return; }
                toppled[hit]=.001f;
            }
            Tool loot=hit<3?Tool.Pelt:Tool.Meat; int n=game?2:1;
            string shot=head && (hit<3 || game)?"Clean shot    /    ":"";
            if(state.Room(loot)>=n && state.Add(loot,n)) { Tell(shot+(n>1?n+" × ":"")+RanchState.Names[(int)loot]+"    /    $"+RanchState.Price(loot)*n); view.Equip(tool,armed); }
            else { at.y=0; Drop(new Stack(loot,n),at,false); }
        }

        // A shot animal rolls onto its side and lies there for a little while.
        void Topple(float dt)
        {
            for(int i=0;i<Wild;i++)
            {
                if(toppled[i]<=0) continue;
                float before=toppled[i]; toppled[i]+=dt;
                var body=animals[i];
                if(toppled[i]>7) { toppled[i]=0; body.gameObject.SetActive(false); continue; }
                float Down(float t) { t=Mathf.Clamp01(t/.42f); return t*t*(3-2*t); }
                body.Rotate(0,0,(Down(toppled[i])-Down(before))*84,Space.Self);
                float level=Country.Ground(body.position.x,body.position.z);
                var at=body.position; at.y=level+(i<3?.17f:0)*Down(toppled[i])-Mathf.Max(0,toppled[i]-6)*.6f; body.position=at;
            }
        }

        // The nearest living thing along a line. Nearly touching counts, a little more so far away.
        int Target(Vector3 from,Vector3 line,float reach,out float at,out bool head)
        {
            int best=-1; float near=reach; bool brain=false;
            void Try(int id,Transform body,Vector3 a,Vector3 b,float r,bool skull=false)
            {
                Vector3 start=body.TransformPoint(a),along=body.TransformPoint(b)-start,gap=start-from;
                float slant=Vector3.Dot(line,along),size=along.sqrMagnitude,ahead=Vector3.Dot(line,gap),drop=size-slant*slant;
                float s=drop>.00001f?Mathf.Clamp01((slant*ahead-Vector3.Dot(along,gap))/drop):0;
                float t=ahead+slant*s;
                r=r*body.lossyScale.x+.03f+Mathf.Max(0,t)*.005f;
                float miss=(gap+along*s-line*t).sqrMagnitude;
                if(t<=0 || miss>r*r) return;
                t=Mathf.Max(.01f,t-Mathf.Sqrt(r*r-miss));
                if(t>=near) { if(id==best && skull && t<near+.12f) brain=true; return; }
                near=t; best=id; brain=skull;
            }
            bool Near(Transform body) => body && body.gameObject.activeInHierarchy && (body.position-from).sqrMagnitude<(reach+2)*(reach+2);
            for(int i=0;i<Wild;i++)
            {
                var body=animals[i];
                if(life[i]<=0 || !Near(body)) continue;
                if(i<3)
                {
                    Try(i,body,new(0,.60f,-.20f),new(0,.60f,.42f),.20f); Try(i,body,new(0,.24f,-.12f),new(0,.24f,.46f),.15f);
                    Try(i,body,new(0,.80f,-.32f),new(0,.72f,-.50f),.14f,true);
                }
                else if(i>5 && i<9) Try(i,body,new(0,.06f,0),new(0,.50f,0),.11f);
                else { Try(i,body,new(0,.05f,0),new(0,.12f,0),.24f); Try(i,body,new(0,.15f,-.08f),new(0,.17f,-.21f),.12f,true); }
            }
            for(int i=0;i<view.GameCount;i++)
            {
                var body=view.Game(i);
                if(!view.GameAlive(i) || !Near(body)) continue;
                Try(Wild+i,body,new(0,.74f,-.22f),new(0,.74f,.46f),.22f); Try(Wild+i,body,new(0,.3f,-.22f),new(0,.3f,.46f),.11f);
                Try(Wild+i,body,new(0,.74f,-.22f),new(0,.90f,-.40f),.11f); Try(Wild+i,body,new(0,1.0f,-.48f),new(0,.80f,-.59f),.13f,true);
            }
            if(gang!=null) for(int i=0;i<gang.Length;i++)
            {
                if(!state.Stands(i) || !view.BanditUp(i)) continue; var (feet,hip,neck,skull)=view.BanditBody(i);
                Try(Outlaws+i,view.World,hip,neck,.19f); Try(Outlaws+i,view.World,feet,hip,.13f); Try(Outlaws+i,view.World,skull,skull+Vector3.up*.06f,.12f,true);
            }
            if(!riding && Near(view.HorseBody)) { Try(Gentle,view.HorseBody,new(0,1.0f,-.75f),new(0,1.0f,.75f),.38f); Try(Gentle,view.HorseBody,new(0,1.3f,-.8f),new(0,1.7f,-1.2f),.25f); }
            if(Near(view.Gus)) Try(Gentle+1,view.Gus,new(0,.2f,0),new(0,1.5f,0),.32f);
            for(int i=0;i<6;i++) if(Near(view.Grazing(i))) Try(Gentle+2+i,view.Grazing(i),i<3?new(0,.95f,-.55f):new(0,.45f,-.35f),i<3?new(0,.95f,.6f):new(0,.6f,.35f),.42f);
            at=near; head=brain; return best;
        }

        // How far a bullet gets before the land, a tree, a rock or a wall stops it.
        float Wall(Vector3 from,Vector3 line,float reach,out Country.Stuff stuff)
        {
            const float step=.17f;
            stuff=default;
            for(float t=.25f;t<reach;t+=step)
            {
                if(!Hits(from+line*t,out stuff)) continue;
                float low=t-step,high=t;
                for(int i=0;i<5;i++) { float mid=(low+high)/2; if(Hits(from+line*mid,out _)) high=mid; else low=mid; }
                return high;
            }
            return reach;
        }

        bool Hits(Vector3 at,out Country.Stuff stuff)
        {
            float x=at.x,z=at.z,ground=Country.Ground(x,z),up=at.y-ground;
            stuff=Country.Stuff.Dirt;
            if(ground< -.25f && at.y< -.12f || up<.04f && RanchLand.Shore(x,z)<1) { stuff=Country.Stuff.Water; return true; }
            if(up<0) return true;
            if(up>16) return false;
            if(!Country.Ranch(x,z))
            {
                if(Country.Struck(x,at.y,z,out stuff)) return true;
                stuff=Country.Stuff.Wood;
                return up<3.4f && TrainAt(at);
            }
            stuff=Country.Stuff.Wood;
            if(up<3.5f && Mathf.Abs(x+4.6f)<2.64f && z>2.3f && z<6.45f) return true;
            if(up<1.3f && Mathf.Abs(x-10.4f)<1.72f && Mathf.Abs(z-2.83f)<1.09f) return true;
            var p=state.At(Mathf.RoundToInt(x),Mathf.RoundToInt(z));
            if(p==null) return false;
            var giant=state.Giant(p); if(giant!=null) p=giant;
            if(p.obstacle!=Obstacle.None)
            {
                var kind=Growth.Of(p.obstacle);
                if(!kind.solid || up>kind.height) return false;
                var gap=at-RanchView.Spot(p); gap.y=0; float wide=gap.magnitude;
                if(kind.tool==Tool.Axe) return wide<(kind.giant?.72f:p.obstacle==Obstacle.Elder || p.obstacle==Obstacle.Stump?.42f:.24f);
                stuff=kind.tool==Tool.Pick?Country.Stuff.Stone:Country.Stuff.Wood;
                float f=up/kind.height; return wide<(kind.giant?1.25f:.52f)*Mathf.Sqrt(1-f*f);
            }
            p=state.Anchor(p);
            if(p==null) return false;
            return p.piece==Piece.Barn || Plans.Processor(p.piece)?up<3.4f:p.piece==Piece.Shed?up<2.2f:p.piece==Piece.Silo?up<4.4f:p.piece==Piece.Trough && up<.55f;
        }

        // The same crosshair with a tool in hand: a dot, brackets that close on anything the tool can work, faint when it is
        // out of reach, and a cross when it wants another tool.
        void Sights()
        {
            float x=Width/2,y=Height/2; var shade=new Color(.05f,.03f,.02f,.55f);
            void Bar(float dx,float dy,float w,float h,Color c) { Fill(new Rect(x+dx-w/2-1,y+dy-h/2-1,w+2,h+2),new Color(shade.r,shade.g,shade.b,shade.a*c.a)); Fill(new Rect(x+dx-w/2,y+dy-h/2,w,h),c); }
            var mark=armed || riding?Mark.Idle:toolMark;
            var ink=mark==Mark.Ready?Gold:mark==Mark.Wrong?new Color(.90f,.42f,.27f):new Color(Ivory.r,Ivory.g,Ivory.b,mark==Mark.Far?.5f:.85f);
            if(mark==Mark.Wrong)
            {
                for(int pass=0;pass<2;pass++) for(int d=-5;d<=5;d++) foreach(int s in new[]{-1,1})
                    Fill(new Rect(x+d-(pass==0?2:1),y+s*d-(pass==0?2:1),pass==0?4:2,pass==0?4:2),pass==0?new Color(.05f,.03f,.02f,.22f):ink);
                return;
            }
            Bar(0,0,4,4,ink);
            if(mark==Mark.Idle) return;
            // The brackets jump on each stroke.
            float gap=(mark==Mark.Far?14:10)+Mathf.Clamp(cooldown,0,.33f)*21;
            foreach(int sx in new[]{-1,1}) foreach(int sy in new[]{-1,1}) { Bar(sx*(gap-2.5f),sy*gap,7,2,ink); Bar(sx*gap,sy*(gap-2.5f),2,7,ink); }
        }

        // Four ticks that close in as the aim steadies, sized to where the bullet can really go.
        void Crosshair()
        {
            if(!aiming) { LineHud(); if(LookMode) Sights(); return; }
            Vector2 at=LookMode?new Vector2(Width/2,Height/2):Event.current.mousePosition;
            float gap=4+Height*.5f*Mathf.Tan(spread*Mathf.Deg2Rad)/Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad);
            bool cross=sight==Sight.Friend || sight==Sight.Barred;
            var ink=sight==Sight.Prey?new Color(.93f,.24f,.14f):cross?new Color(.80f,.76f,.70f,.85f):view.braced?Gold:Ivory;
            var shade=new Color(.05f,.03f,.02f,.6f);
            void Tick(float x,float y,float w,float h,Color c) { Fill(new Rect(at.x+x-w/2-1,at.y+y-h/2-1,w+2,h+2),shade); Fill(new Rect(at.x+x-w/2,at.y+y-h/2,w,h),c); }
            void Slash(float from,float to,Color c)
            {
                for(int pass=0;pass<2;pass++)
                    foreach(int sx in new[]{-1,1}) foreach(int sy in new[]{-1,1})
                        for(float d=from;d<=to;d+=1) Fill(new Rect(at.x+sx*d-(pass==0?2:1),at.y+sy*d-(pass==0?2:1),pass==0?4:2,pass==0?4:2),pass==0?new Color(.05f,.03f,.02f,.22f):c);
            }
            if(cross) Slash(0,5,ink);
            else
            {
                foreach(int s in new[]{-1,1}) { Tick(s*(gap+6),0,11,3,ink); Tick(0,s*(gap+6),3,11,ink); }
                Tick(0,0,3,3,ink);
            }
            if(markTime<=0) return;
            if(Event.current.type==EventType.Repaint) markTime-=Time.unscaledDeltaTime;
            Slash(8,markKill?17:14,markKill?new Color(.95f,.30f,.16f):Color.white);
        }
    }
}
