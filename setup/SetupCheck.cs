using System;
using System.IO;
partial class Setup {
 public static void RunTest(){
  Init();
  if(!home.EndsWith("silver-check-01"))throw new Exception("Use isolated home");
  local=home;Install();CheckFiles(cache,false);Console.WriteLine("PASS isolated install "+cache);
 }
}
class Tester{static int Main(){try{Setup.RunTest();return 0;}catch(Exception ex){Console.Error.WriteLine(ex.Message);return 1;}}}
