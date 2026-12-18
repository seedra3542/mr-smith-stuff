namespace MrSmithPet
{
    public sealed class Question
    {
        public string Q; public string[] A; public int Correct;
        public Question(string q, int correct, params string[] a) { Q = q; A = a; Correct = correct; }
    }

    public static class Quiz
    {
        public static readonly Question[] All =
        {
            new Question("What does i++ do?", 0, "Adds 1 to i", "Deletes i", "Prints i"),
            new Question("Binary 101 equals?", 1, "3", "5", "7"),
            new Question("Which one is NOT a loop?", 2, "for", "while", "if"),
            new Question("HTML stands for?", 0, "HyperText Markup Language", "High Tech Modern Language", "Home Tool Markup Language"),
            new Question("Git command that saves a snapshot?", 0, "git commit", "git sleep", "git erase"),
            new Question("Big-O of binary search?", 1, "O(n)", "O(log n)", "O(n^2)"),
            new Question("Index of the first array element in most languages?", 0, "0", "1", "-1"),
            new Question("What is a bug?", 1, "A feature", "A mistake in code", "A type of loop"),
            new Question("Which type stores true/false?", 1, "string", "boolean", "float"),
            new Question("How many bits in a byte?", 1, "4", "8", "16"),
            new Question("Which is a programming language?", 0, "Python", "Photoshop", "Chrome"),
            new Question("CPU stands for?", 0, "Central Processing Unit", "Computer Power Unit", "Core Program Utility"),
            new Question("What is 5 % 2?", 1, "2", "1", "0"),
            new Question("Recursion is when a function...", 0, "calls itself", "never ends", "has no name"),
            new Question("What does == do?", 1, "Assigns a value", "Compares values", "Ends a line"),
        };

        public static readonly string[] Jokes =
        {
            "Why do programmers prefer dark mode? Because light attracts bugs.",
            "There are 10 kinds of people: those who know binary and those who don't.",
            "A SQL query walks into a bar, sees two tables and asks: can I join you?",
            "Tip: name your variables like someone else will read them. That someone is future you.",
            "Tip: read the error message. All of it. Twice.",
            "It works on my machine! ...Then we'll ship your machine.",
            "Tip: commit early, commit often, write messages you can understand later.",
            "Why did the developer go broke? He used up all his cache.",
            "Tip: if you can't explain it to a rubber duck, you don't understand it yet.",
            "Debugging: being the detective in a crime movie where you are also the murderer.",
        };

        public static readonly string[][] Lessons =
        {
            new[] { "print(\"Hello, World!\")", "That's line one of every course." },
            new[] { "for i in range(3):", "    print(i)", "Prints 0, 1, 2. We count from zero!" },
            new[] { "1010 (binary) = 10", "8 + 0 + 2 + 0 = 10" },
            new[] { "if age >= 18:", "    print(\"adult\")", "else: print(\"minor\")" },
            new[] { "O(1) < O(log n) < O(n) < O(n^2)", "Pick your algorithm wisely." },
        };
    }
}
