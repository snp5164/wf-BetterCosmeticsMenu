using GDWeave;
using GDWeave.Godot;
using GDWeave.Godot.Variants;
using GDWeave.Modding;

namespace BetterCosmeticsMenu;

public class Mod : IMod {
    public Mod(IModInterface mod) {
        mod.RegisterScriptMod(new FastLookup());
        mod.RegisterScriptMod(new SkipUnchangedRefresh());
        mod.RegisterScriptMod(new ShowSourceMod());
        mod.RegisterScriptMod(new FixTooltipHeight());
    }
    public void Dispose() { }
}

// replaces cosmetic_data.keys().has(id) with cosmetic_data.has(id) in globals.gd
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

        // find the refresh function, bulk constant and yield line BUT if they're missing then don't do anything
        // i don't think any mod actually changes these but better safe than sorry :pray:
        var refresh = Find(t, i => t[i].Type == TokenType.PrFunction
            && t[i + 1] is IdentifierToken { Name: "_refresh" });
        var bulk = Find(t, i => t[i] is IdentifierToken { Name: "bulk" }
            && t[i + 1].Type == TokenType.OpGreater
            && t[i + 2] is ConstantToken);
        var yieldTok = refresh == -1 ? -1 : t.FindIndex(refresh, x => x.Type == TokenType.PrYield);
        var yieldEnd = yieldTok == -1 ? -1 : t.FindIndex(yieldTok, x => x.Type == TokenType.Newline);
        if (refresh == -1 || bulk == -1 || yieldEnd == -1) return t;

        // change bulk to 64, add new refresh logic and the variables to track
        // how many cosmetics are unlocked and the list generation counter
        t[bulk + 2] = new ConstantToken(new IntVariant(63));
        t.InsertRange(yieldEnd, ScriptTokenizer.Tokenize("if ic_my != ic_gen: return", 3));

        var bodyStart = Find(t, i => i > refresh && t[i].Type == TokenType.Newline) + 1;
        t.InsertRange(bodyStart, ScriptTokenizer.Tokenize(
            "if PlayerData.cosmetics_unlocked.hash() == ic_last: return emit_signal(\"_cosmetic_update\")\n" +
             "ic_last = PlayerData.cosmetics_unlocked.hash()\n" +
             "ic_gen += 1\n" +
             "var ic_my = ic_gen\n", 1));

        t.InsertRange(t.Count - 1, ScriptTokenizer.Tokenize("var ic_last = 0\nvar ic_gen = 0"));

        return t;
    }
}

// in cosmetic_button.gd, adds "from ModId.itemId" under the description of modded cosmetics
// maybe it's possible to show a prettier formatting for the name? like "from (mod) by (author)"
// i think leaving it like this is better tho because this is supposed to be for information purposes anyway
class ShowSourceMod : IScriptMod {
    public bool ShouldRun(string path) => path == "res://Scenes/HUD/CosmeticMenu/cosmetic_button.gdc";

    public IEnumerable<Token> Modify(string path, IEnumerable<Token> tokens) {
        var t = tokens.ToList();

        // find "body = data" from "$tooltip_node.body = data.desc"
        var body = -1;
        for (var i = 0; i + 2 < t.Count; i++) {
            if (t[i] is IdentifierToken { Name: "body" }
                && t[i + 1].Type == TokenType.OpAssign
                && t[i + 2] is IdentifierToken { Name: "data" }) {
                body = i;
                break;
            }
        }
        if (body == -1) return t;

        // find the newline that ends that line then insert the new one after it
        var lineEnd = t.FindIndex(body, x => x.Type == TokenType.Newline);
        if (lineEnd == -1) return t;
        t.InsertRange(lineEnd + 1, ScriptTokenizer.Tokenize(
            "if \".\" in id: $tooltip_node.body += \"\n[color=#b48141]from \" + id.left(id.find_last(\".\")) + \"[/color]\"", 1));

        return t;
    }
}

// in tooltip.gd, makes the tooltip size follow the text's height instead of the label's current size
// we do this by using "get_content_height()" instead of "body.rect_size.y" for the height calc
// this is kiiiinda hacky?? i think???? but if it ain't broke... well okay it was broke but now it's fixed so who gaf
class FixTooltipHeight : IScriptMod {
    public bool ShouldRun(string path) => path == "res://Scenes/Singletons/Tooltips/tooltip.gdc";

    public IEnumerable<Token> Modify(string path, IEnumerable<Token> tokens) {
        var t = tokens.ToList();
        for (var i = 0; i + 5 < t.Count; i++) {
            if (t[i] is IdentifierToken { Name: "body" }
                && t[i + 2] is IdentifierToken { Name: "rect_size" }
                && t[i + 4] is IdentifierToken { Name: "y" }
                && t[i + 5].Type == TokenType.OpAdd) {

                t[i + 2] = new IdentifierToken("get_content_height");
                t[i + 3] = new Token(TokenType.ParenthesisOpen);
                t[i + 4] = new Token(TokenType.ParenthesisClose);
                break;
            }
        }
        return t;
    }
}