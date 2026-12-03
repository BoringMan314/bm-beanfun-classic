using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace Beanfun
{
    /// <summary>
    /// CoreCalculator.xaml 的互動邏輯
    /// </summary>
    public partial class CoreCalculator : Window
    {
        public ObservableCollection<string> MustSkills { get; private set; } =
            new ObservableCollection<string>();
        private ObservableCollection<string> _mainSkillSource = new ObservableCollection<string>();
        private int _useOtherSkillCount = 0;
        public ObservableCollection<string> MainSkillSource
        {
            get
            {
                if (_mainSkillSource.Count != MustSkills.Count + _useOtherSkillCount + 1)
                {
                    _mainSkillSource = new ObservableCollection<string>(MustSkills);
                    for (int i = 0; i <= _useOtherSkillCount; i++)
                    {
                        _mainSkillSource.Add(
                            string.Format("{0}{1}", TryFindResource("Others"), i + 1)
                        );
                    }
                }
                return _mainSkillSource;
            }
        }
        private ObservableCollection<string> _secondarySkillSource =
            new ObservableCollection<string>();
        public ObservableCollection<string> SecondarySkillSource
        {
            get
            {
                if (_secondarySkillSource.Count != MustSkills.Count + 1)
                {
                    _secondarySkillSource = new ObservableCollection<string>(MustSkills);
                    _secondarySkillSource.Add(TryFindResource("Others") as string);
                }
                return _secondarySkillSource;
            }
        }
        public ObservableCollection<CoreItem> CoreItems { get; private set; } =
            new ObservableCollection<CoreItem>();

        public CoreCalculator()
        {
            InitializeComponent();
            DataContext = this;
        }

        private void btn_AddMustSkill_Click(object sender, RoutedEventArgs e)
        {
            if (t_SkillName.Text == "")
            {
                this.errorMessage(TryFindResource("SkillNameIsEmpty") as string);
                return;
            }
            if (MustSkills.Contains(t_SkillName.Text))
            {
                this.errorMessage(TryFindResource("SkillNameIsRepeat") as string);
                return;
            }
            MustSkills.Add(t_SkillName.Text);
            c_Skill1.ItemsSource = MainSkillSource;
            c_Skill2.ItemsSource = SecondarySkillSource;
            c_Skill3.ItemsSource = SecondarySkillSource;
            btn_Calculator.Content = string.Format(
                TryFindResource("CaculatorCore") as string,
                this.mustCoreCount(),
                MustSkills.Count
            );
            t_SkillName.Text = "";
        }

        private void btn_AddCore_Click(object sender, RoutedEventArgs e)
        {
            if (c_Skill1.Text == "" || c_Skill2.Text == "" || c_Skill3.Text == "")
            {
                this.errorMessage(TryFindResource("CoreSkillNameIsEmpty") as string);
                return;
            }
            if (
                c_Skill1.Text == c_Skill2.Text
                || c_Skill1.Text == c_Skill3.Text
                || c_Skill2.Text == c_Skill3.Text
                    && c_Skill2.Text != TryFindResource("Others") as string
            )
            {
                this.errorMessage(TryFindResource("CoreSkillNameIsRepeat") as string);
                return;
            }
            CoreItem item = new CoreItem(c_Skill1.Text, c_Skill2.Text, c_Skill3.Text);
            if (CoreItems.Contains(item))
            {
                this.errorMessage(TryFindResource("CoreIsRepeat") as string);
                return;
            }
            CoreItems.Add(item);
            if (
                item.skill1
                == string.Format("{0}{1}", TryFindResource("Others"), _useOtherSkillCount + 1)
            )
            {
                _useOtherSkillCount++;
                c_Skill1.ItemsSource = MainSkillSource;
            }
        }

        private void btn_DeleteCore_Click(object sender, RoutedEventArgs e)
        {
            if (l_Cores.SelectedItem is CoreItem)
            {
                CoreItems.Remove((CoreItem)l_Cores.SelectedItem);
            }
        }

        private async void btn_Calculator_Click(object sender, RoutedEventArgs e)
        {
            btn_Calculator.IsEnabled = false;
            int must_count = this.mustCoreCount();
            CoreItem[] items = CoreItems.ToArray();
            string[] skills = MustSkills.ToArray();

            layoutRoot.IsEnabled = false;
            try
            {
                List<List<CoreItem>> result = await Task.Run(
                    () => FindPerfectCores(items, skills, must_count)
                );
                if (result.Count <= 0)
                {
                    t_Result.Text =
                        (TryFindResource("NotFindPerfectCore") as string) + "\r\nBy:LinTx";
                }
                else
                {
                    string r = "";
                    for (int i = 0; i < result.Count; i++)
                    {
                        List<CoreItem> group = result[i];
                        r += string.Format(TryFindResource("CoreGroup") as string, i + 1) + "\r\n";
                        foreach (CoreItem item in group)
                        {
                            r = r + item.ToString() + "\r\n";
                        }
                        r = r + "\r\n";
                    }
                    r = r + "By:LinTx";
                    t_Result.Text = r;
                }
            }
            catch (Exception ex)
            {
                this.errorMessage(ex.Message);
            }
            finally
            {
                layoutRoot.IsEnabled = true;
                btn_Calculator.IsEnabled = true;
            }
        }

        private static List<List<CoreItem>> FindPerfectCores(
            CoreItem[] items,
            string[] skills,
            int mustCount
        )
        {
            List<List<CoreItem>> result = new List<List<CoreItem>>();
            if (items.Length < mustCount)
                return result;

            HashSet<string> distinctMains = new HashSet<string>();
            foreach (CoreItem item in items)
                distinctMains.Add(item.skill1);
            if (distinctMains.Count < mustCount)
                return result;

            bool[,] covers = new bool[items.Length, skills.Length];
            int[,] prefixes = new int[items.Length + 1, skills.Length];
            for (int i = 0; i < items.Length; i++)
            {
                for (int skillIndex = 0; skillIndex < skills.Length; skillIndex++)
                {
                    covers[i, skillIndex] =
                        items[i].skill1 == skills[skillIndex]
                        || items[i].skill2 == skills[skillIndex]
                        || items[i].skill3 == skills[skillIndex];
                    prefixes[i + 1, skillIndex] =
                        prefixes[i, skillIndex] + (covers[i, skillIndex] ? 1 : 0);
                }
            }

            int[] counts = new int[skills.Length];
            HashSet<string> usedMains = new HashSet<string>();
            List<int> chosen = new List<int>(mustCount);

            Action<int, int> visit = null;
            visit = (limit, remaining) =>
            {
                if (limit < remaining)
                    return;
                for (int skillIndex = 0; skillIndex < skills.Length; skillIndex++)
                {
                    if (
                        counts[skillIndex]
                            + Math.Min(remaining, prefixes[limit, skillIndex])
                        < 2
                    )
                        return;
                }
                if (remaining == 0)
                {
                    List<CoreItem> group = new List<CoreItem>(chosen.Count);
                    for (int i = chosen.Count - 1; i >= 0; i--)
                        group.Add(items[chosen[i]]);
                    result.Add(group);
                    return;
                }

                for (int index = remaining - 1; index < limit; index++)
                {
                    CoreItem item = items[index];
                    if (!usedMains.Add(item.skill1))
                        continue;
                    chosen.Add(index);
                    for (int skillIndex = 0; skillIndex < skills.Length; skillIndex++)
                    {
                        if (covers[index, skillIndex])
                            counts[skillIndex]++;
                    }
                    visit(index, remaining - 1);
                    for (int skillIndex = 0; skillIndex < skills.Length; skillIndex++)
                    {
                        if (covers[index, skillIndex])
                            counts[skillIndex]--;
                    }
                    chosen.RemoveAt(chosen.Count - 1);
                    usedMains.Remove(item.skill1);
                }
            };

            visit(items.Length, mustCount);
            return result;
        }

        private int mustCoreCount()
        {
            int count = (int)Math.Ceiling((double)MustSkills.Count * 2 / 3);
            if (count < 2)
                count = 2;
            return count;
        }

        private void errorMessage(string message)
        {
            MessageBox.Show(
                message,
                TryFindResource("SystemInfo") as string,
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );
        }

        private void btn_DeleteMustSkill_Click(object sender, RoutedEventArgs e)
        {
            if (l_MustSkills.SelectedItem is string)
            {
                MustSkills.Remove((string)l_MustSkills.SelectedItem);
                c_Skill1.ItemsSource = MainSkillSource;
                c_Skill2.ItemsSource = SecondarySkillSource;
                c_Skill3.ItemsSource = SecondarySkillSource;
                btn_Calculator.Content = string.Format(
                    TryFindResource("CaculatorCore") as string,
                    this.mustCoreCount(),
                    MustSkills.Count
                );
            }
        }
    }

    public class CoreItem : IEquatable<CoreItem>
    {
        public string skill1 { get; }
        public string skill2 { get; }
        public string skill3 { get; }

        public CoreItem(string skill1, string skill2, string skill3)
        {
            this.skill1 = skill1;
            this.skill2 = skill2;
            this.skill3 = skill3;
        }

        public override int GetHashCode()
        {
            int hash1 = skill1.GetHashCode();
            int hash2 = skill2.GetHashCode();
            int hash3 = skill3.GetHashCode();
            return hash1 + hash2 + hash3;
        }

        public override string ToString()
        {
            return string.Format(
                "{0}({1})/{2}/{3}",
                this.skill1,
                Application.Current.TryFindResource("Main"),
                this.skill2,
                this.skill3
            );
        }

        public bool Equals(CoreItem other)
        {
            return this.skill1 == other.skill1
                && (
                    this.skill2 == other.skill2 && this.skill3 == other.skill3
                    || this.skill2 == other.skill3 && this.skill3 == other.skill2
                );
        }

        public string[] Skills
        {
            get { return new string[] { this.skill1, this.skill2, this.skill3 }; }
        }
    }
}
