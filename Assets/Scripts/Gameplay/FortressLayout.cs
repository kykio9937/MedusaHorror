using UnityEngine;
namespace MedusaHorror.Gameplay
{
    /// <summary>主城更换完整地图后，旧检查点保留进度并回到本版安全出生点。</summary>
    public sealed class FortressLayout:MonoBehaviour
    {
        public int revision=2;
        public Vector3 safeSpawn;
        public Vector3 ResolveCheckpoint(Vector3 saved,int savedRevision)=>savedRevision==revision?saved:safeSpawn;
    }
}
