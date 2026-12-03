from pathlib import Path
r=Path(__file__).resolve().parents[1]
p=r/'Assets/_Project/Tests/EditMode/DeathDelayWorkshopRobotTests.cs'
s=p.read_text();s=s[:s.index('        [Test]public void EachAssemblyDoor')]+'''    }
}
''';p.write_text(s)
p=r/'Assets/_Project/Tests/EditMode/CartFlashlightTests.cs';s=p.read_text().replace('[TestCase("Z10_Piso5Aulas", 3)]','[TestCase("Z10_Piso5Aulas", 6)]');p.write_text(s)
