using Xunit;
using static SMBMod.Tests.Pico8.Bench;

namespace SMBMod.Tests.Pico8;

public class P8LanguageTests
{
    [Theory]
    [InlineData("a=7 a+=1 a*=2 a-=1 a/=2 printh(a)", "7.5")]
    [InlineData("a=7 a\\=2 a^=2 a%=5 printh(a)", "4")]
    [InlineData("a=\"x\" a..=1 ..\"y\" printh(a)", "x1y")]
    [InlineData("a=12 a&=10 a|=1 a^^=3 a<<=2 a>>=1 printh(a)", "20")]
    [InlineData("a=-1 a>>>=8 a>><=4 a<<>=4 printh(tostr(a,true))", "0x00ff.ff00")]
    [InlineData("t={n=1} t.n+=2 t[\"n\"]*=3 printh(t.n)", "9")]
    [InlineData("a=2 a*=1+2 printh(a)", "6")]
    public void Compound_assignment(string code, string result) => Assert.Equal([result], Run(code));

    [Fact]
    public void Compound_assignment_evaluates_its_target_once() =>
        Assert.Equal(["1", "5"], Run("n=0 t={5} function i() n+=1 return 1 end t[i()]+=0 printh(n) printh(t[1])"));

    [Theory]
    [InlineData("a=1\nif (a==1) printh(\"yes\") printh(\"too\")\nprinth(\"end\")", "yes|too|end")]
    [InlineData("a=2\nif (a==1) printh(\"yes\") else printh(\"no\")\nprinth(\"end\")", "no|end")]
    [InlineData("a=2\nif (a==1) printh(\"yes\") printh(\"too\")\nprinth(\"end\")", "end")]
    [InlineData("a=0\nwhile (a<3) a+=1\nprinth(a)", "3")]
    [InlineData("a=1 b=2\nif (a==1) and (b==2) then printh(\"long\") end", "long")]
    public void One_line_conditions(string code, string result) => Assert.Equal(result, string.Join("|", Run(code)));

    [Fact]
    public void Question_mark_prints() =>
        Assert.Equal(["7", "0"], Run("cls()\n?\"\\f7#\",0,0\nprinth(pget(0,0))\nprinth(pget(60,60))"));

    [Theory]
    [InlineData("1!=2", "true")]
    [InlineData("1~=1", "false")]
    [InlineData("7\\2,-7\\2", "3|-4")]
    [InlineData("5^^1,~0==-0x0.0001,@0x5f2c", "4|true|0")]
    [InlineData("0x7fff+1", "-32768")]
    [InlineData("2^3^2", "512")]
    [InlineData("-2^2", "-4")]
    [InlineData("1 ..2", "12")]
    [InlineData("#\"abc\"+#{1,2}", "5")]
    [InlineData("not nil==true", "true")]
    [InlineData("1<2==true", "true")]
    [InlineData("\"10\"+5", "15")]
    [InlineData("nil and 1 or 3,false or 2", "3|2")]
    [InlineData("\"a\"<\"b\",\"Z\"<\"a\"", "true|true")]
    public void Operators(string expression, string result) => Assert.Equal(result, Eval(expression));

    [Theory]
    [InlineData("\"\\65\\x42\\z   c\"", "abc")]
    [InlineData("[[a]b]]", "a]b")]
    [InlineData("[==[a]]b]==]", "a]]b")]
    [InlineData("#\"\\n\\t\\0\"", "3")]
    public void Strings(string expression, string result) => Assert.Equal(result, Eval(expression), ignoreCase: true);

    [Fact]
    public void Comments() => Assert.Equal(["1"], Run("-- one\n// two\n--[[ three\n four ]] printh(1) --[==[ ]] ]==]"));

    [Fact]
    public void Goto_and_nested_breaks() =>
        Assert.Equal(["1,1 1,2 2,1 2,2 "], Run("""
            s=""
            for i=1,3 do
              for j=1,3 do
                if (i==3) goto done
                if (j==3) goto next
                s..=i..","..j.." "
              end
              ::next::
            end
            ::done::
            printh(s)
            """));

    [Fact]
    public void Closures_capture_each_turn_of_a_loop() =>
        Assert.Equal(["1 2 3 "], Run("f={} for i=1,3 do f[i]=function() return i end end s=\"\" for g in all(f) do s..=g()..\" \" end printh(s)"));

    [Fact]
    public void Varargs()
    {
        Assert.Equal(["3", "2", "[nil]", "1,2,3"], Run("""
            function f(...) local a,b=... printh(select("#",...)) printh(b) return ... end
            t={f(1,2,3)} printh(t[4])
            printh(t[1]..","..t[2]..","..t[3])
            """));
        Assert.Equal(["2"], Run("function f() return 1,2 end t={(f())} t2={f(),f()} printh(#t2-#t)"));
    }

    [Fact]
    public void Metatables() =>
        Assert.Equal(["4,6", "default x", "called 3", "true", "true", "true", "2", "a..b", "raw [nil]", "set k"], Run("""
            v={}
            v.__index=v
            v.__add=function(a,b) return new(a.x+b.x,a.y+b.y) end
            v.__eq=function(a,b) return a.x==b.x end
            v.__lt=function(a,b) return a.x<b.x end
            v.__le=function(a,b) return a.x<=b.x end
            v.__len=function(a) return 2 end
            v.__concat=function() return "a..b" end
            v.__call=function(self,n) return "called "..n end
            function new(x,y) return setmetatable({x=x,y=y},v) end
            a,b=new(1,2),new(3,4)
            c=a+b
            printh(c.x..","..c.y)
            printh(setmetatable({},{__index=function(t,k) return "default "..k end}).x)
            printh(a(3))
            printh(a==new(1,9)) printh(a<b) printh(a<=b)
            printh(#a)
            printh(a.."")
            printh("raw "..tostr(rawget(a,"__add")))
            t=setmetatable({},{__newindex=function(t,k,v) printh("set "..k) end})
            t.k=1
            """));

    [Fact]
    public void Coroutines() =>
        Assert.Equal(["true 1", "suspended", "true 12", "true end", "dead", "false"], Run("""
            c=cocreate(function(a) local b=yield(a) yield(a+b) return "end" end)
            function go(...) local ok,v=coresume(c,...) printh(tostr(ok).." "..tostr(v)) end
            go(1) printh(costatus(c)) go(11) go() printh(costatus(c))
            printh(tostr((coresume(c))))
            """));

    [Fact]
    public void Coroutines_yield_through_calls_and_metamethods() =>
        Assert.Equal(["1", "2", "3"], Run("""
            function deep(n) if n>0 then deep(n-1) else yield(1) end end
            m=setmetatable({},{__index=function() yield(2) return 3 end})
            c=cocreate(function() deep(20) yield(m.x) end)
            for i=1,3 do local _,v=coresume(c) printh(v) end
            """));

    [Fact]
    public void An_error_in_a_coroutine_stays_in_it() =>
        Assert.Equal(["false", "on"], Run("c=cocreate(function() local x=nil x.y=1 end) printh(tostr((coresume(c)))) printh(\"on\")"));

    [Fact]
    public void Table_functions() =>
        Assert.Equal(["4", "b", "3", "acd", "x", "cd", ""], Run("""
            t={"a","b","c"} add(t,"d") printh(#t)
            printh(deli(t,2)) printh(#t)
            s="" foreach(t,function(v) s..=v end) printh(s)
            add(t,"x",1) printh(t[1])
            del(t,"x") del(t,"a") printh(t[1]..t[2])
            printh(tostr(del(t,"zz")))
            """));

    [Fact]
    public void Removing_while_iterating_with_all_skips_nothing() =>
        Assert.Equal(["0"], Run("t={1,2,3,4,5} for v in all(t) do del(t,v) end printh(#t)"));

    [Theory]
    [InlineData("sub(\"hello\",2,3),sub(\"hello\",-3),sub(\"hello\",2,true)", "el|llo|ello")]
    [InlineData("ord(\"a\"),chr(104,105),#split(\"1,2,,x\")", "97|hi|4")]
    [InlineData("split(\"1,a\")[1]+1,split(\"abcd\",2)[2]", "2|cd")]
    [InlineData("tonum(\"0x1f\"),tonum(\"zz\")", "31")]
    [InlineData("tostr(true),tostr(10,true),tostr({})", "true|0x000a.0000|[table]")]
    [InlineData("type(1),type(\"\"),type({}),type(print),type(cocreate(print))", "number|string|table|function|thread")]
    [InlineData("min(3),max(-1),mid(5,1,3),flr(-0.5),ceil(0.5)", "0|0|3|-1|1")]
    [InlineData("unpack({1,2,3},2)", "2|3")]
    public void Library(string expression, string result) => Assert.Equal(result, Eval(expression));

    [Theory]
    [InlineData("x=nil\ny=x.z", "line 2")]
    [InlineData("\n\nfoo()", "line 3")]
    [InlineData("x={}+1", "line 1")]
    public void Runtime_errors_name_the_line(string code, string expected) => Assert.StartsWith(expected, Error(code));

    [Theory]
    [InlineData("if x then")]
    [InlineData("x=")]
    [InlineData("for i=1 do end")]
    [InlineData("x=\"abc")]
    [InlineData("goto nowhere")]
    [InlineData("break")]
    [InlineData("--[[ open")]
    [InlineData("local function end")]
    public void Broken_programs_fail_and_do_not_throw(string code) => Assert.NotEqual("", Error(code));

    [Theory]
    [InlineData("function f() return 1+f() end f()")]
    [InlineData("t=setmetatable({},{}) getmetatable(t).__index=function(t,k) return t[k] end x=t.a")]
    public void Endless_recursion_fails(string code) => Assert.NotEqual("", Error(code));

    [Fact]
    public void Deeply_nested_source_does_not_overflow_the_stack()
    {
        Assert.NotEqual("", Error("x=" + new string('(', 50_000) + "1" + new string(')', 50_000)));
        Assert.NotEqual("", Error("x=" + string.Concat(Enumerable.Repeat("{", 50_000))));
        Assert.NotEqual("", Error("x=" + string.Concat(Enumerable.Repeat("-", 1)) + string.Concat(Enumerable.Repeat("not ", 50_000)) + "1"));
    }

    [Fact]
    public void Endless_memory_use_fails() => Assert.NotEqual("", Error("t={} s=\"abcdefgh\" while true do s..=s add(t,s) end"));
}
