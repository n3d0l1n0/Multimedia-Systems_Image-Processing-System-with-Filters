namespace MmsFormat
{
    public interface IKoder
    {
        byte[] Kompresuj(byte[] sirovi, int sirina, int visina, int kanali);
        byte[] Dekompresuj(byte[] kompresovani, int sirina, int visina, int kanali);
    }
}