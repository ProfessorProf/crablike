using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CrablikeRemix.Factories;

namespace CrablikeRemix.GameObjects
{
    public class ManualPage
    {
        public string ID { get; set; }
        public string Title { get; set; }
        public List<string> Lines { get; set; }

        public ManualPage()
        {
            ID = string.Empty;
            Title = string.Empty;
            Lines = new List<string>();
        }

        public ManualPage(ManualPageTemplate template)
        {
            ID = template.id;
            Title = template.title;
            Lines = Utils.WordWrapString(template.text, 87);
        }

    }
}
