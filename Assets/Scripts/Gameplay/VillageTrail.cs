using UnityEngine;
namespace MedusaHorror.Gameplay {
 public static class VillageTrail {
 public static readonly Vector3 Safe=new Vector3(1457.8f,104.4f,1225.2f);
 static Vector3 V(float x,float z)=>new Vector3(x,0,z);
 public static readonly Vector3[] Line={V(1113,1131),V(1130,1144),V(1146,1150),V(1146,1166),V(1174,1184),V(1222,1201),V(1275,1234),V(1340,1252),V(1390,1286),V(1426,1308),V(1456,1308),V(1456,1295),V(1456,1265)};
 }
}

