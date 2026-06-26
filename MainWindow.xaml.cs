using System;
using System.Collections;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace demo
{//start of namespace
    public partial class MainWindow : Window
    {//start of class

        // CHATBOT DATA
        ArrayList reply = new ArrayList();
        ArrayList ignore = new ArrayList();

        user_name check_name = new user_name();
        chat_bot ai;
        System.Windows.Threading.DispatcherTimer reminderTimer;
        Interest_handler interestsHandler = new Interest_handler();
        Clean_input clean = new Clean_input();

        voice_greeting greet = new voice_greeting();

        string username = "";

        int counting = 0;


        // QUIZ
        int currentQuestionIndex = 0;
        int score = 0;
        string selectedAnswer = "";

        List<Button> answerButtons;
        List<Question_in_quiz> questions;

        Quiz_Question_Load loadQuiz = new Quiz_Question_Load();


        // TASKS
        tasks manage_tasks = new tasks();

        public MainWindow()
        {//start of constructor

            InitializeComponent();


            //load chatbot answers
            new respond(reply, ignore);

            ai = new chat_bot(reply, ignore);

            //play greeting
            greet.greet();

            //create task table
            manage_tasks.CreateTableIfNotExists();

            //quiz

            addAllButtons();

            loadQuiz.autoLoadQuiz(ref questions);

            loadQuestions();

            //start reminder timer
            reminderTimer = new System.Windows.Threading.DispatcherTimer();
            reminderTimer.Interval = TimeSpan.FromSeconds(10);
            reminderTimer.Tick += CheckReminders;
            reminderTimer.Start();

        }//end of constructor


        // QUIZ BUTTONS
        private void addAllButtons()
        {//start of addAllButtons method

            answerButtons = new List<Button>();

            answerButtons.Add(optionButtonOne);
            answerButtons.Add(optionButtonTwo);
            answerButtons.Add(optionButtonThree);
            answerButtons.Add(optionButtonFour);

        }//end of addAllButtons method


        // LOAD FIRST QUESTION
        private void loadQuestions()
        {//start of loadQuestions method

            if (questions == null || questions.Count == 0)
                return;

            if (currentQuestionIndex >= questions.Count)
            {
                question_asked.Text = "Quiz Finished!";

                foreach (Button b in answerButtons)
                {
                    b.IsEnabled = false;
                }

                score_count.Text = "Score : " + score + "/" + questions.Count;

                return;
            }

            Question_in_quiz q = questions[currentQuestionIndex];

            question_asked.Text = q.Text;

            List<string> options = new List<string>();

            options.Add(q.correctAnswer);

            options.AddRange(q.wrongAnswer);

            Random rand = new Random();

            options = options.OrderBy(x => rand.Next()).ToList();

            for (int i = 0; i < 4; i++)
            {
                answerButtons[i].Content = options[i];
                answerButtons[i].Background = Brushes.Gray;
            }

            selectedAnswer = "";

        }//end of loadQuestions method


        // NAVIGATION
        private void chatting(object sender, RoutedEventArgs e)
        {//start of chatting method

            chat_page.Visibility = Visibility.Visible;

            reminderPage.Visibility = Visibility.Hidden;

            HistoryPage.Visibility = Visibility.Hidden;

            LogPage.Visibility = Visibility.Hidden;

            gamePage.Visibility = Visibility.Hidden;

        }//end of chatting method

        private void reminders(object sender, RoutedEventArgs e)
        {//start of reminders method

            chat_page.Visibility = Visibility.Hidden;

            reminderPage.Visibility = Visibility.Visible;

            HistoryPage.Visibility = Visibility.Hidden;

            LogPage.Visibility = Visibility.Hidden;

            gamePage.Visibility = Visibility.Hidden;

            autoLoad_task();

        }//end of reminders method

        private void history(object sender, RoutedEventArgs e)
        {//start of history method

            chat_page.Visibility = Visibility.Hidden;

            reminderPage.Visibility = Visibility.Hidden;

            HistoryPage.Visibility = Visibility.Visible;

            LogPage.Visibility = Visibility.Hidden;

            gamePage.Visibility = Visibility.Hidden;

        }//end of history method

        private void activity(object sender, RoutedEventArgs e)
        {//start of activity method

            chat_page.Visibility = Visibility.Hidden;

            reminderPage.Visibility = Visibility.Hidden;

            HistoryPage.Visibility = Visibility.Hidden;

            LogPage.Visibility = Visibility.Visible;

            gamePage.Visibility = Visibility.Hidden;

        }//end of activity method

        private void game(object sender, RoutedEventArgs e)
        {//start of game method

            chat_page.Visibility = Visibility.Hidden;

            reminderPage.Visibility = Visibility.Hidden;

            HistoryPage.Visibility = Visibility.Hidden;

            LogPage.Visibility = Visibility.Hidden;

            gamePage.Visibility = Visibility.Visible;

        }//end of game method

        private void exit(object sender, RoutedEventArgs e)
        {//start of exit method

            Environment.Exit(0);

        }//end of exit method

        private void proceed(object sender, RoutedEventArgs e)
        {//start of proceed method

            home_grid.Visibility = Visibility.Hidden;

            username_grid.Visibility = Visibility.Visible;

        }//end of proceed method

        // GETTING USERNAME


        private void submit_name(object sender, RoutedEventArgs e)
        {//start of submit_name method

            username = check_name.submit_name(usernames_input, chats);

            if (string.IsNullOrWhiteSpace(username))
            {
                return;
            }

            username_grid.Visibility = Visibility.Hidden;
            MainPage.Visibility = Visibility.Visible;

            // WELCOME MESSAGE (ADD THIS)
            error_method("SecureBuddy",
                "Hey " + username + ", welcome to SecureBuddy");

        }//end of submit_name method


        // SEND MESSAGE METHOD

        private void send(object sender, RoutedEventArgs e)
        {//start of send method
            string userQuestion = question.Text.Trim();

            if (string.IsNullOrWhiteSpace(userQuestion))
            {
                error_method("SecureBuddy", "Please type a question first.");
                return;
            }

            // Show user message
            error_method(username, userQuestion);

            string cleanQuestion = clean.RemoveSpecialCharacters(userQuestion);
            string lower = cleanQuestion.ToLower();


            // TASK / REMINDER HANDLING

            if (lower.Contains("remind") ||
                lower.Contains("reminder") ||
                lower.Contains("set reminder") ||
                lower.Contains("task") ||
                lower.Contains("todo"))
            {
                string dueDate = DateTime.Now.AddMinutes(1).ToString("yyyy-MM-ddTHH:mm:ss");

                manage_tasks.insert_task(
                    username,
                    cleanQuestion,
                    dueDate,
                    "pending"
                );

                error_method("SecureBuddy", "Task saved successfully!");
                Dispatcher.Invoke(() =>
                {
                    autoLoad_task();
                });

                question.Clear();
                return;

            }//end of task/reminder handling


            // INTEREST HANDLING

            if (lower.Contains("interested"))
            {
                string interestReply = interestsHandler.save_interest(
                    cleanQuestion.Split(' '),
                    ignore,
                    username);

                error_method("SecureBuddy", interestReply);

                question.Clear();
                return;
            }


            //  AI RESPONSE

            string response = ai.ai_check(cleanQuestion, username);
            error_method("SecureBuddy", response);

            auto_show_interest();
            question.Clear();

        }//end of send method

        private void CheckReminders(object sender, EventArgs e)
        {//start of CheckReminders method
            using (SqlConnection connect = new SqlConnection(
                @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=master;Integrated Security=True"))
            {
                connect.Open();

                string query = "SELECT task_name, task_dueDate FROM demo_tasks WHERE task_status='pending'";

                SqlCommand cmd = new SqlCommand(query, connect);
                SqlDataReader reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    string task = reader["task_name"].ToString();
                    string due = reader["task_dueDate"].ToString();

                    if (DateTime.TryParse(due, out DateTime dueTime))
                    {
                        if (DateTime.Now >= dueTime)
                        {
                            MessageBox.Show("🔔 Reminder: " + task);
                            MarkTaskDone(task);
                        }
                    }
                }
            }
        }//end of CheckReminders method

        private void MarkTaskDone(string taskName)
        {//start of MarkTaskDone method

            using (SqlConnection connect = new SqlConnection(
                @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=master;Integrated Security=True"))
            {
                connect.Open();

                string query = "UPDATE demo_tasks SET task_status='done' WHERE task_name=@name";

                SqlCommand cmd = new SqlCommand(query, connect);
                cmd.Parameters.AddWithValue("@name", taskName);

                cmd.ExecuteNonQuery();
            }

        }//end of MarkTaskDone method


        // CHAT DISPLAY

        private void error_method(string name, string message)
        {//start of error_method

            Border border = new Border();

            border.Margin = new Thickness(0, 2, 0, 2);
            border.Padding = new Thickness(8);
            border.CornerRadius = new CornerRadius(8);
            border.BorderThickness = new Thickness(1);

            bool bot = name.ToLower().Contains("securebuddy");

            if (bot)
            {
                border.Background = Brushes.White;
                border.BorderBrush = Brushes.Black;
            }
            else
            {
                border.Background = Brushes.Black;
                border.BorderBrush = Brushes.Gray;
            }

            TextBlock txt = new TextBlock();

            txt.TextWrapping = TextWrapping.Wrap;

            txt.Inlines.Add(new Run()
            {
                Text = name + ": ",
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.DeepSkyBlue
            });

            txt.Inlines.Add(new Run()
            {
                Text = message,
                Foreground = bot ? Brushes.Black : Brushes.White
            });

            border.Child = txt;

            chats.Items.Add(border);

            chats.ScrollIntoView(chats.Items[chats.Items.Count - 1]);

        }//end of error_method


        // USER INTEREST REMINDER
        private void auto_show_interest()
        {//start of auto_show_interest method

            counting++;

            if (counting >= 2) // show more often for testing
            {
                if (!string.IsNullOrWhiteSpace(username))
                {
                    string reminder = interestsHandler.reminder(username);

                    if (!string.IsNullOrWhiteSpace(reminder))
                    {
                        error_method("SecureBuddy", reminder);
                    }
                }

                counting = 0;
            }

        }//end of auto_show_interest method



        //QUIZ METHODS
        private void optionSelected(object sender, RoutedEventArgs e)
        {//start of optionSelected method

            Button clicked = sender as Button;

            if (clicked == null)
                return;

            // Reset all buttons
            foreach (Button btn in answerButtons)
            {
                btn.Background = Brushes.Gray;
            }

            // Highlight selected answer
            clicked.Background = Brushes.SteelBlue;

            selectedAnswer = clicked.Content.ToString();

        }//end of optionSelected method

        private void answerButton(object sender, RoutedEventArgs e)
        {//start of answerButton method

            if (string.IsNullOrWhiteSpace(selectedAnswer))
            {
                MessageBox.Show("Please select an answer first.");
                return;
            }

            Question_in_quiz currentQuestion = questions[currentQuestionIndex];

            if (selectedAnswer == currentQuestion.correctAnswer)
            {
                score++;
                MessageBox.Show("Correct!");
            }
            else
            {
                MessageBox.Show(
                    "Incorrect!\n\nCorrect answer: " +
                    currentQuestion.correctAnswer);
            }

            score_count.Text = "Score : " + score;

            currentQuestionIndex++;

            loadQuestions();

        }//end of answerButton method

        // TASKS / REMINDERS
        private void autoLoad_task()
        {//start of autoLoad_task method

            view_tasks.Items.Clear();
            manage_tasks.load_tasks(view_tasks);

            string pending = manage_tasks.get_pending_tasks();

            if (!string.IsNullOrWhiteSpace(pending))
            {
                MessageBox.Show("Pending Tasks:\n\n" + pending);
            }

        }//end of autoLoad_task method

        private void remind_append_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {//start of remind_append_MouseDoubleClick method

            if (view_tasks.SelectedItem == null)
                return;

            string selected = view_tasks.SelectedItem.ToString();

            string[] data = selected.Split('|');

            if (data.Length < 1)
                return;

            int id;

            if (!int.TryParse(data[0], out id))
            {
                MessageBox.Show("Invalid task ID.");
                return;
            }

            MessageBoxResult result = MessageBox.Show(
                "Yes = Mark Done\nNo = Delete",
                "Task Options",
                MessageBoxButton.YesNoCancel,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
                manage_tasks.update_taskStatus(id);
            else if (result == MessageBoxResult.No)
                manage_tasks.delete_task(id);

            autoLoad_task();

        }//end of remind_append_MouseDoubleClick method


        // HISTORY
        private void loadHistory()
        {//start of loadHistory method

            history_append.Items.Clear();

            string file = "interested_topic.txt";

            if (!File.Exists(file))
            {
                history_append.Items.Add("No history available.");
                return;
            }

            string[] lines = File.ReadAllLines(file);

            if (lines.Length == 0)
            {
                history_append.Items.Add("No history available.");
                return;
            }

            foreach (string line in lines)
            {
                history_append.Items.Add(line);
            }

        }//end of loadHistory method


        // ACTIVITY LOG
        private void addLog(string activityText)
        {//start of addLog method

            log_append.Items.Add(
                DateTime.Now.ToString("HH:mm:ss") +
                " - " +
                activityText);

        }//end of addLog method

    }//end of class
}//end of namespace
