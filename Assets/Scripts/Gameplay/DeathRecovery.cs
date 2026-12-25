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
        static Vector3 DropPoint(Vector3 origin)
        {
            if(Physics.Raycast(origin+Vector3.up*.6f,Vector3.down,out var floor,6f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                && floor.normal.y>.6f)return floor.point;
            if(UnityEngine.AI.NavMesh.SamplePosition(origin,out var nav,4,UnityEngine.AI.NavMesh.AllAreas))
                return nav.position;
            return entryPosition;
        }
        public static bool Respawn()
        {
            if(SceneLoader.IsLoading)return false;
            var data=SaveSystem.Data;string scene=SceneManager.GetActiveScene().name;
            float hp=data.health,hunger=data.hunger,thirst=data.thirst;
            DroppedBackpack created=null;
            if(data.items.Count>0)
            {
                var bag=new DroppedBackpack{id=Guid.NewGuid().ToString("N"),scene=scene,position=DropPoint(deathScene==scene?deathPosition:entryPosition)};
                bag.items=data.items.Select(i=>new ItemStack{id=i.id,name=i.name,count=i.count,desc=i.desc,kind=i.kind}).ToList();created=bag;data.droppedBackpacks.Add(bag);data.items.Clear();
            }
            Vector3 point=entryPosition;
            if(scene==CampaignRoute.City)
            {
                var gate=UnityEngine.Object.FindObjectsOfType<WorldTravelPoint>().FirstOrDefault(p=>p.destination==CampaignRoute.Station);
                point=data.fortressOutcome>=3?MedusaHorror.Gameplay.VillageTrail.Safe:gate!=null?gate.transform.position+gate.transform.forward*4:new Vector3(1080,109,1100);
            }
            if(UnityEngine.AI.NavMesh.SamplePosition(point,out var nav,8,UnityEngine.AI.NavMesh.AllAreas))point=nav.position+Vector3.up*.15f;
            data.health=data.wanderer?85:100;data.hunger=data.thirst=100;
            if(!SaveSystem.TrySave())
            {
                data.health=hp;data.hunger=hunger;data.thirst=thirst;
                if(created!=null)
                {
                    data.items.AddRange(created.items);
                    data.droppedBackpacks.Remove(created);
                }
                return false;
            }
            CheckpointSystem.RespawnAt(point);
            return true;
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
