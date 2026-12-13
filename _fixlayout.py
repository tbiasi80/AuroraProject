import re
p=r"app\Views\CharterView.xaml"
s=open(p,encoding="utf-8").read()
s=s.replace('xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"',
            'xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"\n             xmlns:local="clr-namespace:AuroraPlan.Views"',1)
s=s.replace('<StackPanel x:Name="Editor" LostFocus="Editor_LostFocus">',
            '<StackPanel x:Name="Editor" LostFocus="Editor_LostFocus" Margin="0,0,18,0">',1)
pat=re.compile(r'<TextBox Style="\{StaticResource FieldBoxMulti\}" Height="(\d+)" Text="(\{Binding[^"]+\})" Margin="([^"]+)"/>')
s,n=pat.subn(lambda m:'<local:ResizableTextBox FieldHeight="%s" Text="%s" Margin="%s"/>'%(m.group(1),m.group(2),m.group(3)),s)
print("sostituiti:",n)
open(p,"w",encoding="utf-8",newline="\n").write(s)
