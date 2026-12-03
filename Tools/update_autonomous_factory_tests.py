from pathlib import Path
p=Path(__file__).resolve().parents[1]/'Assets/_Project/Tests/EditMode/MetalFactoryTests.cs'
s=p.read_text()
s=s.replace('Assert.That(factory.door.CarPassing,Is.True);','Assert.That(factory.cars[0].GetComponent<PatrolMover2D>().DeliveryActive,Is.True);')
s=s.replace('factory.door.Advance(2);Assert.That(factory.door.Frame,Is.EqualTo(factory.door.openFrame));','')
s=s.replace('factory.Advance(factory.emergenceSeconds+.1f);Assert.That(factory.Emerging,Is.False);','RunDelivery(factory);Assert.That(factory.Emerging,Is.False);')
s=s.replace('factory.Advance(factory.emergenceSeconds+.1f);','RunDelivery(factory);')
idx=s.index('        [TestCase(4,')
s=s[:idx]+'''        static void RunDelivery(TimedCartFactory factory)
        {
            var previous=Physics2D.simulationMode;Physics2D.simulationMode=SimulationMode2D.Script;
            bool approached=false;
            try
            {
                var cart=factory.cars[factory.Produced-1];var mover=cart.GetComponent<PatrolMover2D>();
                var initial=cart.transform.position;factory.Advance(.1f);
                Assert.That(cart.transform.position,Is.EqualTo(initial),"The factory must not drag the robot transform.");
                for(int i=0;i<2500&&factory.Emerging;i++)
                {
                    var before=(Vector2)cart.transform.position;mover.AdvanceDelivery(.02f);Physics2D.Simulate(.02f);
                    var delta=(Vector2)cart.transform.position-before;
                    if(delta.sqrMagnitude>.000001f)Assert.That(Vector2.Dot(delta.normalized,mover.Facing),Is.GreaterThan(.9f),"Car artwork must face its actual movement.");
                    factory.Advance(.02f);factory.door.Advance(.02f);approached|=factory.door.CarPassing;
                }
                Assert.That(factory.Emerging,Is.False,"The robot must reach the corridor using its own movement.");
                Assert.That(approached,Is.True,"The robot must approach and activate the metal door.");
                Assert.That(Vector2.Distance(cart.transform.position,factory.exit.position),Is.LessThan(.08f));
            }
            finally{Physics2D.simulationMode=previous;}
        }
'''+s[idx:]
p.write_text(s)
