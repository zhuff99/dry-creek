using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace DryCreek
{
    // Read-only import. The two world maps differ, so anchor field coordinates at the porch.
    public static class GodotRanch
    {
        static readonly string[] Items={"","hoe","watering_can","corn_seeds","bean_seeds","axe","pickaxe","scythe",
            "hammer","saw","corn","beans","wood","stone","fiber","coyote_pelt","snake_meat","revolver_rounds"};
        static readonly string[] Pieces={"","fence","gate","lantern_post"};
        static readonly string[] Areas={"farm","cabin_interior","town","general_store","carpenter_shop"};
        static string Key(XElement el) => (string)el.Attribute("item")??el.Name.LocalName;
        static int Number(XElement el,int fallback=0) => el==null?fallback:(int)double.Parse(el.Value,CultureInfo.InvariantCulture);
        static IEnumerable<XElement> Rows(XElement data) => data?.Elements()??Array.Empty<XElement>();

        static Stack ReadItem(XElement el,RanchState game)
        {
            if((string)el.Attribute("type")=="null") return default;
            int id=Array.IndexOf(Items,(string)el.Element("item"));
            int amount=Number(el.Element("count"),1);
            if(id<=0 || amount<1 || amount>RanchState.Max((Tool)id)) throw new InvalidDataException("Unrecognized Godot stack");
            if((Tool)id==Tool.Water) game.water=Number(el.Element("charge"));
            return new Stack((Tool)id,amount);
        }

        static Plot FindSite(RanchState game,string key,HashSet<Plot> used,bool debris)
        {
            var xy=key.Split(',');
            int x=int.Parse(xy[0])-13, z=15-int.Parse(xy[1]);
            int best=int.MaxValue;
            Plot nearest=null;
            foreach(var p in game.plots)
            {
                if(used.Contains(p) || debris && p.obstacle==Obstacle.None) continue;
                int score=Math.Abs(x-p.x)+Math.Abs(z-p.z);
                if(score<best) { best=score; nearest=p; }
            }
            if(nearest!=null) used.Add(nearest);
            return nearest;
        }

        static void ImportFields(RanchState game,XElement farm)
        {
            foreach(var p in game.plots) { p.tilled=false; p.ClearPlant(); }
            var cleared=new HashSet<Plot>();
            foreach(var key in Rows(farm.Element("cleared_debris")))
            {
                var p=FindSite(game,key.Value,cleared,true);
                if(p!=null) p.obstacle=Obstacle.None;
            }
            foreach(var hit in Rows(farm.Element("debris_damage")))
            {
                var p=FindSite(game,Key(hit),cleared,true);
                if(p!=null) p.hits=Math.Min(p.HitsNeeded-1,Number(hit));
            }
            var used=new HashSet<Plot>();
            var damage=new Dictionary<string,int>();
            foreach(var hit in Rows(farm.Element("built_damage"))) damage[Key(hit)]=Number(hit);
            foreach(string category in new[]{"built","plots"})
            foreach(var el in Rows(farm.Element(category)))
            {
                string key=Key(el);
                var p=FindSite(game,key,used,false);
                if(p==null) throw new InvalidDataException("Godot field exceeds Unity plot capacity");
                p.obstacle=Obstacle.None; p.hits=0;
                if(category=="built")
                {
                    int id=Array.IndexOf(Pieces,el.Value);
                    if(id<=0) throw new InvalidDataException("Unknown building");
                    p.piece=(Piece)id;
                    if(damage.TryGetValue(key,out int broken)) p.broken=broken;
                }
                else
                {
                    p.tilled=true;
                    p.plant=((string)el.Element("crop")) switch {
                        "corn"=>Plant.Corn, "beans"=>Plant.Beans, "" or null=>Plant.None,
                        _=>throw new InvalidDataException("Unknown crop")
                    };
                    p.growth=Number(el.Element("days_grown")); p.dry=Number(el.Element("dry_days"));
                    p.wet=(bool?)el.Element("watered")??false;
                }
            }
            game.Root();
        }

        public static RanchState Read(string json)
        {
            using var reader=JsonReaderWriterFactory.CreateJsonReader(Encoding.UTF8.GetBytes(json),new XmlDictionaryReaderQuotas());
            var root=XElement.Load(reader);
            var data=root.Element("state");
            if(Number(root.Element("version"))!=1 || Number(root.Element("day"))<1 || data?.Element("inventory")==null ||
               data.Element("farm")==null) throw new InvalidDataException("Invalid Godot ranch");
            var game=RanchState.Start(false);
            game.bag=new Stack[27]; game.day=Number(root.Element("day"));
            game.cash=Number(data.Element("money"));
            game.selected=Math.Max(0,Math.Min(8,Number(data.Element("selected_slot"))));
            game.health=Number(data.Element("health"),10); game.loaded=Number(data.Element("rounds_loaded"),6);
            game.limit=Number(data.Element("stamina_ceiling"),100);
            game.energy=Number(data.Element("stamina"),(int)game.limit);
            game.damage=Number(data.Element("cabin_damage"));
            game.plan=(Piece)Math.Max(1,Array.IndexOf(Pieces,(string)data.Element("blueprint")));
            foreach(var job in Rows(data.Element("works"))) if(job.Value=="well") game.well=true;
            int slot=0;
            foreach(var el in Rows(data.Element("inventory"))) game.bag[slot++]=ReadItem(el,game);
            // Map the existing central field first. The new acreage keeps its wilderness.
            ImportFields(game,data.Element("farm"));
            foreach(var area in Rows(data.Element("ground_items")))
            {
                int index=Array.IndexOf(Areas,Path.GetFileNameWithoutExtension(Key(area)));
                if(index<0) throw new InvalidDataException("Unknown map for dropped goods");
                // Keep loose goods accessible near each area's entrance, outside furniture.
                foreach(var item in area.Elements())
                    game.drops.Add(new Loose { stack=ReadItem(item,game),area=(Place)index,
                        x=index==0?-4.6f:index==2?-19:0,z=index==0?.26f:index==2?0:-2.41f });
            }
            game.ExpandRanch(); game.version=8;
            return game;
        }
    }
}
