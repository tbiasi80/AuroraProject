import glob,re,os
pat=re.compile(r'#([0-9A-Fa-f]{6})\b')
colors=set()
files=[]
for p in glob.glob("app\\**\\*.xaml",recursive=True):
    if os.path.abspath(p).endswith("App.xaml"): continue
    s=open(p,encoding="utf-8").read()
    found=set(pat.findall(s))
    if found:
        colors.update(found); files.append(p)
for p in glob.glob("app\\**\\*.cs",recursive=True):
    s=open(p,encoding="utf-8").read()
    found=set(re.findall(r'Brush\("#([0-9A-Fa-f]{6})"\)',s))
    if found:
        colors.update(found); files.append(p)
print("colori distinti:",len(colors),"file:",len(set(files)))
block="\n        <!-- Colori dinamici generati per i temi -->\n"+"\n".join('        <SolidColorBrush x:Key="C%s" Color="#FF%s"/>'%(c.upper(),c.upper()) for c in sorted(colors))
app="app\\App.xaml"
s=open(app,encoding="utf-8").read()
s=s.replace("    </Application.Resources>",block+"\n    </Application.Resources>")
open(app,"w",encoding="utf-8",newline="\n").write(s)
# replace in XAML (not App.xaml)
for p in set(files):
    if p.endswith(".xaml"):
        s=open(p,encoding="utf-8").read()
        s=pat.sub(lambda m:'{DynamicResource C%s}'%m.group(1).upper(),s)
        open(p,"w",encoding="utf-8",newline="\n").write(s)
# replace C# Brush("#x")
for p in set(files):
    if p.endswith(".cs"):
        s=open(p,encoding="utf-8").read()
        s=re.sub(r'Brush\("#([0-9A-Fa-f]{6})"\)',lambda m:'ThemeBrush("C%s")'%m.group(1).upper(),s)
        open(p,"w",encoding="utf-8",newline="\n").write(s)
print("sostituzioni fatte")
