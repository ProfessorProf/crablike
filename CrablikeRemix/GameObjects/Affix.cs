using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CrablikeRemix.Factories;
using GoRogue.DiceNotation;

namespace CrablikeRemix.GameObjects
{
    public class Affix
    {
        public string ID { get; set; }
        public string Name { get; set; }
        public int Priority { get; set; }
        public string? Option { get; set; }
        public string Description { get; set; }
        public bool IsPrefix { get; set; }
        public bool IsCurse { get; set; }
        public bool IsHeader { get; set; }
        public bool IsIntrinsic { get; set; }
        public bool HasLevel { get; set; }
        public int Rank { get; set; }
        public float Value { get; set; }

        public Affix(AffixTemplate template, string? option = null)
        {
            ID = template.id!;
            Priority = template.priority;

            if (template.options != null && template.options.Length > 0)
            {
                if (string.IsNullOrEmpty(option))
                {
                    int i = Dice.Roll($"1d{template.options.Length}-1");
                    Option = template.options[i];
                    Name = template.nameOptions![i];
                } 
                else
                {
                    int i = Array.IndexOf(template.options, option);
                    Option = option;
                    if(i < 0 || i >= template.nameOptions!.Length)
                    {
                        throw new Exception($"Names/Options mismatch: {template.id}, {option}, {i}");
                    }
                    Name = template.nameOptions![i];
                }
            }
            else
            {
                Name = template.name!;
                Option = string.Empty;
            }
            Description = template.description!;
            IsHeader = false;
            IsPrefix = template.isPrefix;
            HasLevel = template.hasLevel;
            IsCurse = template.isCurse;
            Value = template.value;
            Rank = 1;
        }
    }
}
