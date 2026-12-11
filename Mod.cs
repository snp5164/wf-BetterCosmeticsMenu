using GDWeave;
using GDWeave.Godot;
using GDWeave.Godot.Variants;
using GDWeave.Modding;

namespace InstantCosmetics;

public class Mod : IMod {
    public Mod(IModInterface mod) {
        mod.RegisterScriptMod(new FastLookup());
        mod.RegisterScriptMod(new SkipUnchangedRefresh());
    }
    public void Dispose() { }
}

// replaces cosmetic_data.keys().has(id) with cosmetic_data.has(id) in globals
class FastLookup : IScriptMod {
    public bool ShouldRun(string path) => path == "res://Scenes/Singletons/globals.gdc";

    public IEnumerable<Token> Modify(string path, IEnumerable<Token> tokens) {
        var t = tokens.ToList();
        for (var i = 0; i + 6 < t.Count; i++) {
            if (t[i] is IdentifierToken { Name: "cosmetic_data" }
                && t[i + 2] is IdentifierToken { Name: "keys" }
                && t[i + 6] is IdentifierToken { Name: "has" }) {
                t.RemoveRange(i + 1, 4);
            }
        }
        return t;
    }
}

// in cosmetic_menu.gd, only rebuild the menu when your cosmetics have changed,
// and build 64 buttons per frame instead of 9
class SkipUnchangedRefresh : IScriptMod {
    public bool ShouldRun(string path) => path == "res://Scenes/HUD/CosmeticMenu/cosmetic_menu.gdc";

    static int Find(List<Token> t, Func<int, bool> match) {
        for (var i = 0; i + 2 < t.Count; i++)
            if (match(i)) return i;
        return -1;
    }

    public IEnumerable<Token> Modify(string path, IEnumerable<Token> tokens) {
        var t = tokens.ToList();

        // find the refresh function and bulk constant BUT if they're missing then don't do anything
        // i don't think any mod actually changes these but better safe than sorry :pray:
        var refresh = Find(t, i => t[i].Type == TokenType.PrFunction
            && t[i + 1] is IdentifierToken { Name: "_refresh" });
        var bulk = Find(t, i => t[i] is IdentifierToken { Name: "bulk" }
            && t[i + 1].Type == TokenType.OpGreater
            && t[i + 2] is ConstantToken);
        if (refresh == -1 || bulk == -1) return t;

        // change bulk to 64, add new refresh logic and the variable to track how many cosmetics are unlocked
        t[bulk + 2] = new ConstantToken(new IntVariant(64));

        var bodyStart = Find(t, i => i > refresh && t[i].Type == TokenType.Newline) + 1;
        t.InsertRange(bodyStart, ScriptTokenizer.Tokenize(
            "if PlayerData.cosmetics_unlocked.hash() == ic_last: return emit_signal(\"_cosmetic_update\")\n" +
             "ic_last = PlayerData.cosmetics_unlocked.hash()\n", 1));

        t.InsertRange(t.Count - 1, ScriptTokenizer.Tokenize("var ic_last = 0"));

        return t;
    }
}