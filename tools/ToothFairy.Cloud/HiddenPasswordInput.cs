namespace ToothFairy.CloudOperator;

public static class HiddenPasswordInput
{
    public static string Read(Func<ConsoleKeyInfo> readKey)
    {
        // Keep an over-length sentinel, so >128 characters are rejected rather
        // than silently accepted as a truncated password. Backspace stays usable.
        var chars=new List<char>();var overflow=0;
        while(true)
        {
            var key=readKey();
            if(key.Key==ConsoleKey.Enter)break;
            if(key.Key==ConsoleKey.Backspace)
            {
                if(overflow>0)overflow--;else if(chars.Count>0)chars.RemoveAt(chars.Count-1);
            }
            else if(!char.IsControl(key.KeyChar))
            {
                if(chars.Count<129)chars.Add(key.KeyChar);else overflow++;
            }
        }
        return new string(chars.ToArray());
    }
}
