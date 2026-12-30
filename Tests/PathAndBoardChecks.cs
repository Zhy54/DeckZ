using DeckZ.Classes;

namespace DeckZ;

public sealed partial class MainWindow
{
    private static void PathAndBoardChecks()
    {
        var order = new AlphanumComparatorFast();
        const string path = @"D:\Example\1.0.2.4-beta.10\app\TrialProfile\UserCache\Files\";
        string[] names = ["10.json", "1", "2.json", "0.json", "11", "3.json"];
        var paths = names.Select(name => path + name).ToArray();
        Array.Sort(paths, order);
        Check(paths.Select(Path.GetFileName).SequenceEqual(["0.json", "1", "2.json", "3.json", "10.json", "11"]),
            "numeric file and group order");
        Check(order.Compare(path + "００９.json", path + "١٠.json") < 0, "mixed decimal alphabets");
        Check(order.Compare(path + "0", path + "00") < 0 &&
              order.Compare(path + "010.2", path + "10.3") < 0, "leading zeroes and further runs");
        Check(order.Compare("D:/a2/21.json", "D:/a10/1.json") < 0, "different directories");
        Check(order.Compare(path + new string('9', 140), path + '1' + new string('0', 140)) < 0, "very long digit run");
        Check(order.Compare("2.json", "02.json") < 0 && order.Compare(null, "x") == 0 &&
              order.Compare("x", 123) == 0, "legacy boundaries and non-strings");

        foreach (int count in new[] { 12, 127, 128, 256 })
        {
            var ids = Enumerable.Range(0, count).Select(i => "item" + i).ToArray();
            var board = new FreeLayout();
            board.Arrange(ids, 10);
            board.Arrange(ids, 10);
            board.Arrange(ids, 1);
            Check(board[ids[10]] == new FreePoint(0, 1), "resize with unchanged members");
            ids[10] = "replacement";
            board.Arrange(ids, 1);
            Check(board[ids[10]] == new FreePoint(0, 1), "replacement in a reused input array");
            var data = board.Snapshot(ids);
            data[ids[0]] = new FreePoint(0, 500);
            data[ids[1]] = new FreePoint(.9999995, 500);
            data[ids[2]] = new FreePoint(0, 500.75);
            data[ids[3]] = new FreePoint(1, 500);
            board.Arrange(ids, 1);
            board.Load(data);
            board.Arrange(ids, 2);
            Check(board[ids[0]] == data[ids[0]] && board[ids[1]] == data[ids[1]] &&
                  board[ids[2]] != data[ids[2]] && board[ids[3]] != data[ids[3]],
                "load invalidates the cache and checks all points in an occupied cell");
            Check(board.Move(ids[4], ids, 200, 300) && board.Move(ids[5], ids, 200, 300) &&
                  board[ids[5]] == new FreePoint(201, 300), "equal-distance tie prefers the positive X candidate");
            board.Arrange(ids, 2);
            Check(board[ids[4]] == new FreePoint(200, 300) && board[ids[5]] == new FreePoint(201, 300),
                "drag survives remeasure");
            Check(board.Move(ids[6], ids, 4096, 16384) && board.Move(ids[7], ids, 4096, 16384) &&
                  board[ids[7]] == new FreePoint(4095, 16384), "valid candidate at upper boundary");
        }
        Console.WriteLine("PASS numeric sibling paths, exact collision tolerance, cached and indexed layouts");
    }
}
