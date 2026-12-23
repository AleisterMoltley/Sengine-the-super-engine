using Axis75.Animals;
using UnityEngine;

namespace Axis75.Gameplay {
    // Synthetic profiles are for testing rig limits, not breed standards.
    public static class AnimalStairProfiles {
        public static string[] Names(Species species){
            var names=new System.Collections.Generic.List<string>(AnimalBreeds.Names(species));
            if(species==Species.Dog){names.Add("Low long dog");names.Add("Giant dog");}
            else{names.Add("Mini cat");names.Add("Long-legged cat");}
            return names.ToArray();
        }
        public static AnimalShape Get(string name){
            AnimalShape shape;
            switch(name){
                case "Low long dog":
                    shape=AnimalBreeds.Get("Dackel");
                    shape.legs=.32f;shape.back=1.65f;shape.withers=.23f;break;
                case "Giant dog":
                    shape=AnimalBreeds.Get("Berner Sennenhund");
                    shape.withers=1.10f;shape.build=1.48f;shape.legs=1.50f;shape.paws=1.40f;shape.fluff=1;break;
                case "Mini cat":
                    shape=AnimalBreeds.Get("Hauskatze dreifarbig");
                    shape.withers=.14f;shape.legs=.42f;shape.back=1.31f;shape.paws=.82f;break;
                case "Long-legged cat":
                    shape=AnimalBreeds.Get("Orientalisch Kurzhaar");
                    shape.withers=.43f;shape.legs=1.50f;shape.build=.62f;shape.back=1.44f;shape.tail=1.45f;break;
                default:return AnimalBreeds.Get(name);
            }
            return shape.Validated();
        }
        public static float PetStep(AnimalRig rig)=>Mathf.Min(TerrainCourse.Rise,rig.Withers*.32f);
        public static void SetHeight(GameObject stairs,float rise){
            stairs.transform.localScale=new Vector3(1,rise/TerrainCourse.Rise,1);
        }
    }
}
