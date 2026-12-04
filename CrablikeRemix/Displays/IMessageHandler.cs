using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CrablikeRemix.Displays
{
    public interface IMessageHandler
    {
        public abstract void HandleResult(MessageWindow window);
    }
}
