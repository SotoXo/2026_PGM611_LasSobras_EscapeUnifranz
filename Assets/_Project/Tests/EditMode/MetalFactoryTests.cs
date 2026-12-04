using System.Linq;
using System.Reflection;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.Hazards;
using EscapeUNIFRANZ.Narrative;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using UnityEngine;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class MetalFactoryTests
    {
        [Test]public void CarsCanNavigateThroughTheDoorWhileItStillBlocksThePlayer()
        {
            var robot=new GameObject("DoorNavigationCart");var gate=new GameObject("DoorNavigationGate");var person=new GameObject("DoorNavigationPerson");
            try
            {
                robot.transform.position=new Vector2(200,200);robot.AddComponent<MiniAutoController>();
                gate.transform.position=new Vector2(201,200);var wall=gate.AddComponent<BoxCollider2D>();wall.size=new Vector2(.2f,1);gate.AddComponent<MetalFactoryDoor>();Physics2D.SyncTransforms();
                var navigation=System.Activator.CreateInstance(typeof(MiniAutoController).Assembly.GetType("EscapeUNIFRANZ.Hazards.ObstacleRoute2D"),true);var goal=new Vector2(202,200);
                Vector2 Next(Transform unit)=>(Vector2)navigation.GetType().GetMethod("Next").Invoke(navigation,new object[]{(Vector2)unit.position,goal,Vector2.one*.3f,unit,null,.4f,0f});
                Assert.That(Next(robot.transform),Is.EqualTo(goal));
                Assert.That(wall.enabled,Is.True);Assert.That(Physics2D.OverlapPointAll(gate.transform.position),Does.Contain(wall));
                navigation.GetType().GetMethod("Clear").Invoke(navigation,null);person.transform.position=robot.transform.position;
                Assert.That(Next(person.transform),Is.Not.EqualTo(goal));
            }
            finally{Object.DestroyImmediate(person);Object.DestroyImmediate(gate);Object.DestroyImmediate(robot);}
        }
        static void RunDelivery(TimedCartFactory factory)
        {
            var previous=Physics2D.simulationMode;Physics2D.simulationMode=SimulationMode2D.Script;
            bool approached=false;
            try
            {
                var cart=factory.cars[factory.Produced-1];var mover=cart.GetComponent<PatrolMover2D>();
                var initial=cart.transform.position;factory.Advance(.1f);
                Assert.That(cart.transform.position,Is.EqualTo(initial),"The factory must not drag the robot transform.");
                var artwork=(SpriteRenderer)new UnityEditor.SerializedObject(cart).FindProperty("carVisual").objectReferenceValue;
                Assert.That(artwork.color.a,Is.EqualTo(MiniAutoController.DarkBodyOpacity).Within(.001f),"Factory robots must remain faint without a real flashlight beam.");
                for(int i=0;i<2500&&factory.Emerging;i++)
                {
                    var before=(Vector2)cart.transform.position;mover.AdvanceDelivery(.02f);Physics2D.Simulate(.02f);
                    var delta=(Vector2)cart.transform.position-before;
                    if(delta.sqrMagnitude>.000001f)Assert.That(Vector2.Dot(delta.normalized,mover.Facing),Is.GreaterThan(.9f),"Car artwork must face its actual movement.");
                    factory.Advance(.02f);factory.door.Advance(.02f);approached|=factory.door.CarPassing;
                }
                Assert.That(factory.Emerging,Is.False,"The robot must reach the corridor using its own movement. Stopped at "+cart.transform.position);
                Assert.That(approached,Is.True,"The robot must approach and activate the metal door.");
                Assert.That(Vector2.Distance(cart.transform.position,factory.exit.position),Is.LessThan(.08f));
            }
            finally{Physics2D.simulationMode=previous;}
        }
        [TestCase(4,"Z09_Piso4Aulas")][TestCase(5,"Z10_Piso5Aulas")]
        public void ProductionWaitsFortySecondsStopsAtSixAndDoesNotResumeAfterKills(int floor,string name)
        {
            var sessionObject=new GameObject("FactoryTestSession");
            try
            {
                var session=sessionObject.AddComponent<GameSessionController>();session.StartNewGame();
                using(var inspected=SceneInspection.Open("Assets/_Project/Scenes/Zones/"+name+".unity"))
                {
                    var zone=inspected.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();
                    var factory=zone.GetComponentInChildren<TimedCartFactory>();var context=new ZoneRuntimeContext(session,null,null,zone);
                    foreach(var station in zone.GetComponentsInChildren<WorkshopAssemblyAnimation>())station.Initialize(context);
                    factory.Initialize(context);factory.door.Initialize(context);
                    Assert.That(factory.originalCars+factory.cars.Length,Is.EqualTo(6));Assert.That(factory.door.acceptsCard,Is.EqualTo(floor==4));
                    foreach(var cart in factory.cars)
                    {
                        foreach(var init in cart.GetComponentsInChildren<MonoBehaviour>(true).OfType<IZoneRuntimeInitializable>())init.Initialize(context);
                        typeof(MiniAutoController).GetMethod("Awake",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(cart,null);
                    }
                    factory.Advance(39.99f);Assert.That(factory.Produced,Is.Zero);
                    factory.Advance(.02f);Assert.That(factory.Produced,Is.EqualTo(1));Assert.That(factory.Emerging,Is.True);
                    if(floor==4)
                    {
                        Assert.That(factory.cars[0].gameObject.activeSelf,Is.False,"Wait until the assembly door opens.");
                        factory.routes[0].station.Advance(.76f);factory.Advance(.01f);
                        Assert.That(factory.routes[0].station.CurrentFrame,Is.EqualTo(20));
                        Assert.That(zone.GetComponentsInChildren<MiniAutoController>().Count(c=>c.name.StartsWith("Carrito_Taller_")),Is.EqualTo(2));
                    }
                    else
                    {
                        var stairs=zone.GetComponentsInChildren<UStairway>().Single(s=>s.routeId=="original");
                        Assert.That(stairs.rightFlight.Contains(stairs.transform.InverseTransformPoint(factory.cars[0].transform.position)),Is.True,"The robot must appear halfway along the first stair flight.");
                        Assert.That(factory.origin.position.y,Is.LessThan(factory.door.transform.position.y));Assert.That(factory.exit.position.y,Is.GreaterThan(factory.door.transform.position.y));
                    }
                    Assert.That(factory.cars[0].GetComponent<PatrolMover2D>().DeliveryActive,Is.True);
                    Assert.That(factory.door.barrier.enabled,Is.True,"An automatic car opening must still block the player.");
                    RunDelivery(factory);Assert.That(factory.Emerging,Is.False);
                    for(int i=1;i<factory.cars.Length;i++)
                    {
                        factory.cars[i-1].ReceiveMineHit();Physics2D.SyncTransforms();factory.Advance(40.01f);Assert.That(factory.Produced,Is.EqualTo(i+1));
                        if(factory.routes[i].station!=null){factory.routes[i].station.Advance(.76f);factory.Advance(.01f);}
                        RunDelivery(factory);
                    }
                    foreach(var car in factory.cars)car.ReceiveMineHit();factory.Advance(999);Assert.That(factory.originalCars+factory.Produced,Is.EqualTo(6));Assert.That(factory.Emerging,Is.False);
                    factory.Initialize(context);Assert.That(factory.originalCars+factory.Produced,Is.EqualTo(6));Assert.That(factory.cars.All(c=>!c.gameObject.activeSelf),Is.True);
                    if(floor==4)
                    {
                        factory.door.Interact();Assert.That(factory.door.Unlocked,Is.False);
                        session.State.AddItem(MetalFactoryDoor.SecurityCardId);factory.door.Interact();factory.door.Advance(2);
                        Assert.That(factory.door.Unlocked,Is.True);Assert.That(factory.door.barrier.enabled,Is.False);
                        factory.door.Initialize(context);Assert.That(factory.door.Unlocked,Is.True);
                        var pickups=zone.GetComponentsInChildren<ItemPickupInteractable>();Assert.That(pickups.Any(p=>p.ItemId=="workshop_usb"),Is.True);Assert.That(pickups.Any(p=>p.ItemId==MetalFactoryDoor.SecurityCardId),Is.True);
                    }
                    else Assert.That(factory.door.CanInteract,Is.False);
                }
            }
            finally{Object.DestroyImmediate(sessionObject);}
        }
    }
}
