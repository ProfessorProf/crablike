using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace CrablikeRemix.Displays
{
    public class MessageQueue
    {
        string _messageData;
        private Console _messageConsole;
        public Console MessageConsole => _messageConsole;
        public bool Waiting { get; private set; }
        public List<string> MessageHistory { get; private set; }
        public Color LastColor { get; private set; }

        public MessageQueue()
        {
            _messageData = string.Empty;
            _messageConsole = new Console(GameSettings.GAME_WIDTH - 2, GameSettings.MESSAGEQUEUE_HEIGHT);
            _messageConsole.Position = (1, 0);
            MessageHistory = new List<string>();
            LastColor = Color.White;
        }

        /// <summary>
        /// Adds a new message to the queue.
        /// </summary>
        public void SendMessage(string message)
        {
            if (!string.IsNullOrWhiteSpace(_messageData) && !_messageData.EndsWith('\n')) _messageData += " ";
            _messageData += message;
        }

        private void LogMessage(string message)
        {
            if (string.IsNullOrEmpty(message)) return;

            if (MessageHistory.Count >= 100)
            {
                MessageHistory = MessageHistory.GetRange(1, 99);
            }

            MessageHistory.Add(message);
        }

        public void DebugLog(string message)
        {
            if (GameSettings.DEBUG_MODE)
            {
                LogMessage(message);
            }
        }

        public void ShowMessage()
        {
            _messageConsole.Clear();
            
            int row = 0;
            string messageLine = _messageData.TrimStart();
            var nextColor = LastColor;

            while (messageLine.Length > _messageConsole.Width || messageLine.IndexOf('\n') < _messageConsole.Width && messageLine.IndexOf('\n') != -1)
            {
                bool interrupt = row == GameSettings.MESSAGEQUEUE_HEIGHT - 1 || messageLine.IndexOf('\n') < _messageConsole.Width && messageLine.IndexOf('\n') != -1;
                // Message too long, overflow into next line
                var lineWidth = interrupt ? _messageConsole.Width - 7 : _messageConsole.Width;
                
                var effectiveLine = messageLine;
                int effectiveLineWith = lineWidth;
                var regex = new Regex("{{.*?}}");
                var matches = regex.Matches(effectiveLine);
                while(matches.Count > 0 && matches.First().Index < effectiveLineWith)
                {
                    var match = matches[0];
                    effectiveLine = effectiveLine.Substring(0, match.Index) + effectiveLine.Substring(match.Index + match.Length, effectiveLine.Length - (match.Index + match.Length));
                    if(match.Index < lineWidth) effectiveLineWith += match.Length;
                    matches = regex.Matches(effectiveLine);
                }

                var lastWhitespace = messageLine.Substring(0, Math.Min(messageLine.Length, effectiveLineWith)).LastIndexOf(' ');
                var cutoff = lastWhitespace == 0 ? effectiveLineWith : lastWhitespace;
                if (messageLine.IndexOf('\n') > -1 && messageLine.IndexOf('\n') < effectiveLineWith) cutoff = messageLine.IndexOf('\n');
                var newMessage = messageLine.Substring(cutoff + 1);
                messageLine = messageLine.Substring(0, cutoff).TrimStart();
                if (interrupt)
                {
                    LogMessage(messageLine);
                    messageLine += " (more)";
                    nextColor = Utils.PrintLine(_messageConsole, (0, row), messageLine, nextColor, Color.White);
                    _messageData = newMessage;
                    LastColor = nextColor;
                    Waiting = true;
                    return;
                }

                nextColor = Utils.PrintLine(_messageConsole, (0, row), messageLine, nextColor, Color.White);
                LogMessage(messageLine);
                messageLine = newMessage;
                row++;
            }
            Utils.PrintLine(_messageConsole, (0, row), messageLine, nextColor, Color.White);
            LogMessage(messageLine);
            _messageData = string.Empty;
            Waiting = false;
            LastColor = Color.White;
        }

        public void ClearMessages()
        {
            _messageConsole.Clear();
            Waiting = false;
        }

        public bool IsEmpty()
        {
            return string.IsNullOrEmpty(_messageData) && !Waiting;
        }
    }
}
