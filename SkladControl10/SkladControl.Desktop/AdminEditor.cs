using System.Windows;
using System.Windows.Controls;
namespace SkladControl.Desktop;
public class AdminEditor : Window {
 public string[] Values { get; private set; } = [];
 public bool Flag { get; private set; }
 public AdminEditor(string title, string[] labels, string[] initial, string flag, bool initialFlag, bool password = false) {
 Title = title; Width = 430; SizeToContent = SizeToContent.Height; WindowStartupLocation = WindowStartupLocation.CenterOwner;
 var panel = new StackPanel { Margin = new Thickness(20) }; var fields = new List<Func<string>>();
 for (int i=0;i<labels.Length;i++) { panel.Children.Add(new TextBlock { Text=labels[i] }); if (password && i==2) { var box = new PasswordBox(); panel.Children.Add(box); fields.Add(()=>box.Password); } else { var box = new TextBox { Text=initial[i] }; panel.Children.Add(box); fields.Add(()=>box.Text.Trim()); } }
 var check = new CheckBox { Content=flag, IsChecked=initialFlag, Margin=new Thickness(0,12,0,8) }; panel.Children.Add(check); var save=new Button { Content="Сохранить" }; panel.Children.Add(save); save.Click += (_,_)=> { Values=fields.Select(x=>x()).ToArray(); if (string.IsNullOrWhiteSpace(Values[0]) || (password && (string.IsNullOrWhiteSpace(Values[1]) || Values[2].Length<8))) { MessageBox.Show("Заполните обязательные поля. Пароль — минимум 8 символов."); return; } Flag=check.IsChecked==true; DialogResult=true; }; Content=panel;
 }
}