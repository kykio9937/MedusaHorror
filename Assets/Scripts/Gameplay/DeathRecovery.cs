using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using MedusaHorror.Core;
using MedusaHorror.Player;
namespace MedusaHorror.Gameplay
{
    public static class DeathRecovery
    {
        static Vector3 deathPosition,entryPosition;static string deathScene;
        public static void SetEntry(Vector3 position){entryPosition=position;}
        public static void RememberDeath(){var p=UnityEngine.Object.FindObjectOfType<ThirdPersonController>();if(p!=null)deathPosition=p.transform.position;deathScene=SceneManager.GetActiveScene().name;}
        public static void Respawn()
        {
            if(SceneLoader.IsLoading)return;
            var data=SaveSystem.Data;string scene=SceneManager.GetActiveScene().name;
            if(data.items.Count>0)
            {
                var bag=new DroppedBackpack{id=Guid.NewGuid().ToString("N"),scene=scene,position=deathScene==scene?deathPosition:entryPosition};
                bag.items=data.items.Select(i=>new ItemStack{id=i.id,name=i.name,count=i.count,desc=i.desc,kind=i.kind}).ToList();data.droppedBackpacks.Add(bag);data.items.Clear();
            }
            Vector3 point=entryPosition;
            if(scene==CampaignRoute.City)
            {
                var gate=UnityEngine.Object.FindObjectsOfType<WorldTravelPoint>().FirstOrDefault(p=>p.destination==CampaignRoute.Station);
                point=data.fortressOutcome>=3?new Vector3(1207.8f,104.4f,1225.2f):gate!=null?gate.transform.position+gate.transform.forward*4:new Vector3(1080,109,1100);
            }
            if(UnityEngine.AI.NavMesh.SamplePosition(point,out var nav,8,UnityEngine.AI.NavMesh.AllAreas))point=nav.position+Vector3.up*.15f;
            data.health=data.wanderer?85:100;data.hunger=data.thirst=100;SaveSystem.Save();CheckpointSystem.RespawnAt(point);
        }
        public static void SpawnBags()
        {
            string scene=SceneManager.GetActiveScene().name;
            foreach(var bag in SaveSystem.Data.droppedBackpacks.Where(b=>b.scene==scene&&b.items.Count>0))
            {
                var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name="遗失背包";go.transform.position=bag.position+Vector3.up*.25f;go.transform.localScale=new Vector3(.55f,.45f,.35f);go.GetComponent<Collider>().isTrigger=true;
                var recovery=go.AddComponent<DroppedBackpackPickup>();recovery.bagId=bag.id;
            }
        }
    }
}
