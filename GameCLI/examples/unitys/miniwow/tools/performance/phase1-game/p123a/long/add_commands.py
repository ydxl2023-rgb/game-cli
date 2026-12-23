from pathlib import Path
base=Path(__file__).parent
p=base/'LongTrace.cs'
s=p.read_text().replace('    private static BinaryWriter important;', (base/'commands.inc').read_text()+'\n    private static BinaryWriter important;')
s=s.replace('        origin = Stopwatch.GetTimestamp();','        statements = new BinaryWriter(new BufferedStream(File.Create(root+"commands.bin"), 65536));\n        origin = Stopwatch.GetTimestamp();').replace('        names.Close();','        names.Close();\n        statements.Close();')
p.write_text(s)
p=base/'build.py'
p.write_text(p.read_text().replace('"ExecuteInternal"=>"Sql(sql,"+id+")",','"ExecuteInternal"=>"Sql(sql,"+id+")", "Execute"=>"Command(sql,parameters,"+id+")",'))
