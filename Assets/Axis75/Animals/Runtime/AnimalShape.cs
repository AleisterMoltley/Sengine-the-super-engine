using UnityEngine;
using System;
using System.Collections.Generic;

namespace Axis75.Animals
{
    public enum Species { Dog, Cat }
    public enum EarForm { Upright, Drop, Fold, Rose, Tuft }
    public enum Markings { Solid, Saddle, Bicolor, Tricolor, Mask, Points, Tabby, Spots, Merle, Calico, Brindle, Tan, Rosettes }

    /// <summary>Body parameters are ratios in model space. Withers is in metres.</summary>
    [Serializable]
    public sealed class AnimalShape
    {
        public Species species;
        [Range(.14f,1.1f)] public float withers=.56f;
        [Range(.65f,1.65f)] public float back=1;
        [Range(.32f,1.50f)] public float legs=1;
        [Range(.62f,1.48f)] public float build=1;
        [Range(.74f,1.28f)] public float chest=1;
        [Range(0,1)] public float tuck=.4f;
        [Range(.72f,1.38f)] public float head=1;
        [Range(.68f,1.32f)] public float skull=1;
        [Range(.06f,1.50f)] public float muzzle=1;
        [Range(.72f,1.36f)] public float eyes=1;
        public EarForm ears;
        [Range(.55f,1.65f)] public float earSize=1;
        [Range(.64f,1.4f)] public float paws=1;
        [Range(0,1)] public float fluff=.2f;
        [Range(.04f,1.45f)] public float tail=1;
        [Range(.55f,1.80f)] public float tailWidth=1;
        [Range(-1,1)] public float tailCurl;
        public Markings markings;
        [Range(0,1)] public float bib=.2f;
        [Range(0,1)] public float socks=.18f;
        [Range(.45f,2)] public float patternScale=1;
        [Range(1,9999)] public int seed=31;
        public Color coat=new Color(.69f,.43f,.22f), contrast=new Color(.13f,.106f,.09f), white=new Color(.98f,.95f,.89f), iris=new Color(.48f,.265f,.11f);
        public AnimalShape Copy() => (AnimalShape)MemberwiseClone();
        static float Limit(float v,float a,float b) => float.IsFinite(v)?Mathf.Clamp(v,a,b):a;
        public AnimalShape Validated()
        {
            var a=Copy();
            a.withers=Limit(withers,.14f,1.1f);a.back=Limit(back,.65f,1.65f);a.legs=Limit(legs,.32f,1.5f);
            a.build=Limit(build,.62f,1.48f);a.chest=Limit(chest,.74f,1.28f);a.tuck=Limit(tuck,0,1);
            a.head=Limit(head,.72f,1.38f);a.skull=Limit(skull,.68f,1.32f);a.muzzle=Limit(muzzle,.06f,1.5f);
            a.eyes=Limit(eyes,.72f,1.36f);a.earSize=Limit(earSize,.55f,1.65f);a.paws=Limit(paws,.64f,1.4f);
            a.fluff=Limit(fluff,0,1);a.tail=Limit(tail,.04f,1.45f);a.tailWidth=Limit(tailWidth,.55f,1.8f);a.tailCurl=Limit(tailCurl,-1,1);
            a.bib=Limit(bib,0,1);a.socks=Limit(socks,0,1);a.patternScale=Limit(patternScale,.45f,2);a.seed=Mathf.Clamp(seed,1,9999);
            return a;
        }
        public static AnimalShape Blend(AnimalShape a,AnimalShape b,float mix)
        {
            if(a.species!=b.species)throw new ArgumentException("Mix two profiles of the same species.");
            float t=Mathf.Clamp01(mix);
            float L(float x,float y)=>Mathf.Lerp(x,y,t);
            var r=(t<.5f?a:b).Copy();
            r.withers=L(a.withers,b.withers);r.back=L(a.back,b.back);r.legs=L(a.legs,b.legs);r.build=L(a.build,b.build);
            r.chest=L(a.chest,b.chest);r.tuck=L(a.tuck,b.tuck);r.head=L(a.head,b.head);r.skull=L(a.skull,b.skull);
            r.muzzle=L(a.muzzle,b.muzzle);r.eyes=L(a.eyes,b.eyes);r.earSize=L(a.earSize,b.earSize);r.paws=L(a.paws,b.paws);
            r.fluff=L(a.fluff,b.fluff);r.tail=L(a.tail,b.tail);r.tailWidth=L(a.tailWidth,b.tailWidth);r.tailCurl=L(a.tailCurl,b.tailCurl);
            r.socks=L(a.socks,b.socks);r.bib=L(a.bib,b.bib);r.patternScale=L(a.patternScale,b.patternScale);
            r.coat=Color.Lerp(a.coat,b.coat,t);r.contrast=Color.Lerp(a.contrast,b.contrast,t);
            r.white=Color.Lerp(a.white,b.white,t);r.iris=Color.Lerp(a.iris,b.iris,t);return r.Validated();
        }
    }

    /// <summary>Editable artistic starting points. Always returns a copy.</summary>
    public static class AnimalBreeds
    {
        static readonly Dictionary<string,AnimalShape> profiles=new Dictionary<string,AnimalShape>();
        static readonly List<string> dogs=new List<string>(),cats=new List<string>();
        public static string[] Names(Species species) => (species==Species.Cat?cats:dogs).ToArray();
        public static AnimalShape Get(string name) => profiles[name].Copy();
        public static Color Hex(string hex) {ColorUtility.TryParseHtmlString("#"+hex,out Color color);return color;}
        static AnimalBreeds()
        {
            void Add(string name,Species s,float size,float length,float leg,float body,float face,float snout,
                     EarForm ear,float es,float fur,float tl,float curl,Markings marks,string primary,string secondary,
                     float white=0,float feet=0,float tuck=.38f,float skull=1,float width=1,float eyes=1,float chest=1,float paws=1,
                     string iris=null,float scale=1)
            {
                var a=new AnimalShape{species=s,withers=size,back=length,legs=leg,build=body,head=face,muzzle=snout,ears=ear,
                    earSize=es,fluff=fur,tail=tl,tailCurl=curl,markings=marks,coat=Hex(primary),contrast=Hex(secondary),
                    bib=white,socks=feet,tuck=tuck,skull=skull,tailWidth=width,eyes=eyes,chest=chest,paws=paws,
                    iris=Hex(iris??(s==Species.Cat?"8aaa49":"98602f")),seed=31+profiles.Count*19,patternScale=scale};
                profiles.Add(name,a.Validated());(s==Species.Cat?cats:dogs).Add(name);
            }
            const Species D=Species.Dog,C=Species.Cat;
            const EarForm Up=EarForm.Upright,Fl=EarForm.Drop,Ro=EarForm.Rose,Fo=EarForm.Fold,Tu=EarForm.Tuft;
            const Markings Solid=Markings.Solid,Saddle=Markings.Saddle,Mask=Markings.Mask,Tri=Markings.Tricolor,Bi=Markings.Bicolor,
              Point=Markings.Points,Tab=Markings.Tabby,Merle=Markings.Merle,Tan=Markings.Tan;
            const string black="24232a",brown="512f21",cream="fff2da",red="c57230";
            Add("Deutscher Schäferhund",D,.62f,1.12f,1.05f,1,1,1.12f,Up,1.14f,.38f,1.08f,-.46f,Saddle,"bc8147",black);
            Add("Labrador",D,.56f,1.04f,.99f,1.11f,1.06f,.94f,Fl,.82f,.15f,1,-.28f,Solid,"e1b572","b08452",tuck:.19f,skull:1.04f);
            Add("Golden Retriever",D,.58f,1.1f,1,1.06f,1.04f,.96f,Fl,.86f,.69f,1.04f,-.18f,Solid,"e6b360","c28942",width:1.23f);
            Add("Dackel",D,.23f,1.42f,.39f,.91f,.93f,1.13f,Fl,1.18f,.06f,.89f,-.23f,Tan,"30232a","bf6528",width:.75f);
            Add("Welsh Corgi",D,.29f,1.38f,.46f,1.07f,1.08f,.82f,Up,1.38f,.48f,.65f,.26f,Bi,"d78837","a65624",.77f,.65f,.2f);
            Add("Windhund",D,.71f,1.09f,1.43f,.72f,.81f,1.42f,Ro,.74f,.03f,1.33f,-.56f,Solid,"8e98a2","626973",.35f,.2f,1,.76f,.58f,chest:1.21f,paws:.8f);
            Add("Border Collie",D,.52f,1.08f,1.04f,.93f,1,.93f,Fo,1,.63f,1.16f,-.48f,Bi,black,"15141b",.94f,.7f,width:1.2f);
            Add("Siberian Husky",D,.57f,1.04f,1.03f,1,1.03f,.91f,Up,.91f,.6f,1.09f,.59f,Mask,"777f89","323641",.88f,.72f,iris:"61bce9");
            Add("Beagle",D,.36f,1.08f,.86f,1.01f,1.12f,.86f,Fl,1.14f,.11f,.88f,.31f,Tri,red,black,.79f,.67f,eyes:1.12f);
            Add("Dalmatiner",D,.59f,1.03f,1.16f,.92f,.98f,1,Fl,.8f,.04f,1.05f,-.15f,Markings.Spots,"f5f2e9",black,width:.74f);
            Add("Mops",D,.29f,.83f,.65f,1.27f,1.19f,.17f,Fo,.82f,.05f,.67f,.99f,Point,"e1bf90","302b2d",skull:1.17f,eyes:1.27f);
            Add("Französische Bulldogge",D,.31f,.83f,.65f,1.33f,1.21f,.22f,Up,1.14f,.04f,.15f,.12f,Markings.Brindle,"9b6343","352e2f",.53f,.25f,.11f,1.22f,eyes:1.16f);
            Add("Deutsche Dogge",D,.83f,.99f,1.38f,1.02f,.99f,1.07f,Fl,.95f,.03f,1.18f,-.44f,Point,"c9985c",black,.12f,0,.68f,1.09f,.82f,chest:1.16f);
            Add("Chihuahua",D,.19f,.88f,.81f,.81f,1.22f,.44f,Up,1.46f,.15f,.85f,.61f,Bi,"be8549",brown,.45f,.24f,eyes:1.34f);
            Add("Shiba Inu",D,.39f,.93f,.96f,1.02f,1.1f,.77f,Up,.8f,.48f,.86f,.99f,Mask,"cd7137","b04e25",.7f,.45f,width:1.26f);
            Add("Akita",D,.66f,1.06f,1.01f,1.24f,1.13f,.74f,Up,.75f,.6f,.99f,.94f,Mask,"c78142","a3532d",.89f,.45f,skull:1.13f,width:1.33f);
            Add("Rottweiler",D,.64f,1.07f,.99f,1.34f,1.15f,.78f,Fo,.93f,.1f,.88f,.08f,Tan,black,"bc6329",skull:1.18f,paws:1.12f);
            Add("Dobermann",D,.68f,.99f,1.28f,.9f,.93f,1.19f,Fo,.94f,.03f,1.08f,-.06f,Tan,"28282c","ad562a",tuck:.8f,skull:.88f,width:.71f);
            Add("Australian Shepherd",D,.54f,1.1f,1,1,1,.91f,Fo,.94f,.66f,.55f,-.13f,Merle,"a8b2bc",black,.72f,.61f,iris:"90cee7");
            Add("Berner Sennenhund",D,.67f,1.17f,.99f,1.23f,1.16f,.95f,Fl,.92f,.82f,1.09f,-.61f,Tri,"a65a25","211f22",.83f,.42f,.2f,1.1f,1.33f,paws:1.22f);
            Add("Zwergspitz",D,.22f,.86f,.78f,1.03f,1.05f,.55f,Up,.83f,1,.88f,.88f,Solid,"df8d3c","e8ba72",width:1.5f,eyes:1.21f);
            Add("Jack Russell Terrier",D,.28f,1.11f,.77f,.85f,.96f,.9f,Fo,.82f,.13f,.76f,.31f,Markings.Calico,"f7f3ea","9c582e",.6f,.62f);
            Add("Weimaraner",D,.63f,1.08f,1.22f,.95f,.96f,1.15f,Fl,1.08f,.04f,1,-.26f,Solid,"988a80","927e70",tuck:.71f,iris:"d4af53");
            Add("Samojede",D,.55f,1.05f,1,1.1f,1.02f,.8f,Up,.91f,.97f,1.09f,.82f,Solid,cream,"f4e3c9",width:1.44f);
            Add("Europäisch Kurzhaar",C,.25f,1.18f,.93f,.88f,1.04f,.28f,Up,1,.21f,1.14f,.45f,Tab,"ae947a","46342c",.15f,.16f);
            Add("Maine Coon",C,.36f,1.36f,1.04f,1,1.09f,.42f,Tu,1.24f,.93f,1.33f,.07f,Tab,"a68b73","3e3432",.46f,.32f,width:1.52f,paws:1.22f);
            Add("Siamkatze",C,.28f,1.23f,1.14f,.69f,.96f,.31f,Up,1.37f,.04f,1.34f,.13f,Point,cream,"452e2c",skull:.87f,width:.7f,iris:"4fb6ee");
            Add("Britisch Kurzhaar",C,.28f,1.12f,.84f,1.21f,1.14f,.2f,Up,.78f,.36f,1,-.06f,Solid,"798693","677786",skull:1.12f,eyes:1.16f,iris:"eb9e32");
            Add("Perserkatze",C,.26f,1.09f,.73f,1.09f,1.15f,.1f,Up,.72f,1,1.15f,-.23f,Solid,"ebddd1",cream,skull:1.14f,width:1.55f,iris:"9fcdde");
            Add("Bengalkatze",C,.28f,1.23f,1,.91f,.95f,.34f,Up,.88f,.13f,1.2f,.15f,Markings.Rosettes,"d19855","523119",iris:"9abc66");
            Add("Sphynx",C,.25f,1.21f,.99f,.79f,1.03f,.31f,Up,1.51f,0,1.23f,.22f,Solid,"d8ad9f","896c69",width:.56f,eyes:1.13f);
            Add("Ragdoll",C,.31f,1.32f,.92f,1.01f,1.11f,.26f,Up,.97f,.88f,1.26f,.26f,Point,"f4e8d6","766260",.87f,.62f,width:1.33f,iris:"4ba2d2");
            Add("Russisch Blau",C,.27f,1.16f,1.07f,.8f,.96f,.27f,Up,1.15f,.25f,1.17f,.6f,Solid,"64798f","465466",iris:"85d27a");
            Add("Norwegische Waldkatze",C,.33f,1.33f,1,.99f,1.02f,.35f,Tu,1.09f,.91f,1.39f,.47f,Bi,"494849","302d29",.85f,.67f,width:1.5f);
            Add("Scottish Fold",C,.25f,1.13f,.85f,1.12f,1.11f,.22f,Fo,.71f,.38f,1,.17f,Tab,"d6c5a6","665246",skull:1.14f,eyes:1.19f);
            Add("Manx",C,.25f,1.09f,.98f,1.07f,1.02f,.29f,Up,.97f,.31f,.05f,.02f,Bi,"23262e",black,.83f,.47f);
            Add("Abessinier",C,.27f,1.23f,1.1f,.78f,.99f,.36f,Up,1.21f,.12f,1.29f,.3f,Solid,"b36b37","734423",width:.79f);
            Add("Türkisch Van",C,.3f,1.27f,.97f,1,1,.29f,Up,.96f,.62f,1.26f,.21f,Markings.Calico,"f5ebdc","b45d28",.69f,.45f);
            Add("Orientalisch Kurzhaar",C,.26f,1.29f,1.19f,.66f,.98f,.33f,Up,1.61f,.06f,1.35f,.21f,Solid,"332d2b","302d2e",skull:.84f,width:.63f);
            Add("Hauskatze dreifarbig",C,.24f,1.2f,.94f,.93f,1,.27f,Up,.95f,.23f,1.17f,.58f,Markings.Calico,"e69946",black,.86f,.8f);
        }
    }
}
