// ============================================================
// File   : Core/QuizEngine.cs
// Author : Gomolemo Tshenye
// Module : PROG6221 — POE Part 3 (CyberBuddy_GUI)
// Purpose: Cybersecurity quiz logic with event-driven state
//          changes so the GUI can render real buttons (not
//          "type a number") and update a progress bar live
//          (Microsoft Learn, 2025k).
//
// Question content draws on NIST, CISA and NCSC public
// guidance (NIST, 2020; CISA, 2024; NCSC, 2024).
// ============================================================
using System;
using System.Collections.Generic;

namespace CyberBuddy_GUI.Core
{
    /// <summary>One quiz question. Options is null for True/False questions.</summary>
    public class QuizQuestion
    {
        public string QuestionText { get; set; } = string.Empty;
        public List<string>? Options { get; set; } // null = True/False question
        public int CorrectIndex { get; set; }      // 0-based for multiple choice, 0=True/1=False for T/F
        public string Explanation { get; set; } = string.Empty;
        public string Topic { get; set; } = "General";

        public bool IsTrueFalse => Options == null;
    }

    /// <summary>Event payload after the user answers — the UI uses this to render feedback.</summary>
    public class AnswerResult
    {
        public bool IsCorrect { get; set; }
        public string CorrectAnswerText { get; set; } = string.Empty;
        public string Explanation { get; set; } = string.Empty;
        public int ScoreSoFar { get; set; }
        public int QuestionNumber { get; set; }     // 1-indexed
        public int TotalQuestions { get; set; }
        public bool IsQuizFinished { get; set; }
        public string FinalGrade { get; set; } = string.Empty;
    }

    public class QuizEngine
    {
        public List<QuizQuestion> Questions { get; }
        public int CurrentQuestionIndex { get; private set; }
        public int Score { get; private set; }
        public bool IsQuizActive { get; private set; }
        public int Total => Questions.Count;

        /// <summary>
        /// Raised whenever the quiz state changes — UI subscribes to refresh
        /// (Microsoft Learn, 2025k).
        /// </summary>
        public event EventHandler? StateChanged;

        public QuizEngine()
        {
            Questions = LoadQuestions();
        }

        // Question bank — each answer's "Explanation" cites the
        // authoritative source behind the guidance.
        private List<QuizQuestion> LoadQuestions()
        {
            return new List<QuizQuestion>
            {
                // Modern phishing is polished — judge by the request, not the writing (CISA, 2024)
                new QuizQuestion {
                    QuestionText = "Phishing emails always have poor spelling and grammar.",
                    Options = null,
                    CorrectIndex = 1, // False
                    Explanation = "Modern phishing emails are often highly polished and use perfect grammar. Judge by the request, not the writing quality (CISA, 2024).",
                    Topic = "Phishing"
                },
                // VPN purpose — encrypt traffic on local network (Mozilla, 2024)
                new QuizQuestion {
                    QuestionText = "What is the primary purpose of a VPN?",
                    Options = new List<string> { "Speed up your internet", "Encrypt your internet traffic", "Block all viruses automatically", "Make you anonymous to every website" },
                    CorrectIndex = 1,
                    Explanation = "A VPN encrypts the connection between your device and a VPN server, hiding traffic from the local network (Mozilla, 2024).",
                    Topic = "VPN"
                },
                // Credential stuffing — never reuse passwords (NIST, 2020)
                new QuizQuestion {
                    QuestionText = "Using the same password on multiple sites is safe if the password is very long.",
                    Options = null,
                    CorrectIndex = 1, // False
                    Explanation = "If any one site is breached, attackers will try that password on every other service — that's called credential stuffing (NIST, 2020).",
                    Topic = "Passwords"
                },
                // HTTPS = transport encryption, not trust (Mozilla, 2024)
                new QuizQuestion {
                    QuestionText = "What does HTTPS in a URL indicate?",
                    Options = new List<string> { "The connection is encrypted", "The site is government-approved", "The site is immune to hackers", "The site is hosted in the US" },
                    CorrectIndex = 0,
                    Explanation = "HTTPS means TLS/SSL is used to encrypt traffic between your browser and the server. It does not vouch for the site's honesty (Mozilla, 2024).",
                    Topic = "Safe Browsing"
                },
                // Ransomware definition and defence — offline backups (CISA, 2024)
                new QuizQuestion {
                    QuestionText = "Ransomware encrypts your files and demands payment to unlock them.",
                    Options = null,
                    CorrectIndex = 0, // True
                    Explanation = "True. The defence is offline backups — never pay the ransom; payment doesn't guarantee recovery and funds future attacks (CISA, 2024).",
                    Topic = "Malware"
                },
                // Social engineering attacks the human (NCSC, 2024)
                new QuizQuestion {
                    QuestionText = "Which of the following is an example of social engineering?",
                    Options = new List<string> { "Brute-forcing a password", "Exploiting a firewall vulnerability", "Phoning someone and pretending to be IT support", "Running a port scan" },
                    CorrectIndex = 2,
                    Explanation = "Social engineering manipulates human psychology rather than exploiting technical flaws — it goes after the person (NCSC, 2024).",
                    Topic = "Social Engineering"
                },
                // 2FA is not absolute, but very effective (Google Security, 2019)
                new QuizQuestion {
                    QuestionText = "Two-factor authentication (2FA) makes accounts 100% unhackable.",
                    Options = null,
                    CorrectIndex = 1, // False
                    Explanation = "2FA blocks the vast majority of attacks but is not absolute — sophisticated phishing and SIM-swap attacks can sometimes defeat it. Still, turn it on everywhere (Google Security, 2019).",
                    Topic = "2FA"
                },
                // Public Wi-Fi risks (NCSC, 2024)
                new QuizQuestion {
                    QuestionText = "Public Wi-Fi networks are generally safe for online banking.",
                    Options = null,
                    CorrectIndex = 1, // False
                    Explanation = "Public Wi-Fi can be intercepted by attackers using packet sniffers or rogue access points. Use mobile data or a VPN for anything sensitive (NCSC, 2024).",
                    Topic = "Wi-Fi"
                },
                // Phishing: go to the source directly (CISA, 2024)
                new QuizQuestion {
                    QuestionText = "You receive a suspicious email claiming to be from your bank. What should you do?",
                    Options = new List<string> { "Reply asking if it is real", "Log in via the email's link to check", "Open the bank's official app or website directly", "Forward it to friends as a warning" },
                    CorrectIndex = 2,
                    Explanation = "Never trust links in unsolicited emails. Always go to the bank's official site or app yourself, then call them if anything is amiss (CISA, 2024).",
                    Topic = "Phishing"
                },
                // OS updates patch what AV cannot block (CISA, 2024)
                new QuizQuestion {
                    QuestionText = "Installing antivirus software means you no longer need to update your operating system.",
                    Options = null,
                    CorrectIndex = 1, // False
                    Explanation = "Antivirus and OS updates protect against different things. Updates patch security holes that antivirus alone cannot block (CISA, 2024).",
                    Topic = "Malware"
                },
                // Vishing definition (NCSC, 2024)
                new QuizQuestion {
                    QuestionText = "What is 'vishing'?",
                    Options = new List<string> { "Phishing over phone calls", "Phishing via SMS", "Phishing on social media", "Phishing using fake printed letters" },
                    CorrectIndex = 0,
                    Explanation = "Vishing = Voice Phishing — scams over phone calls, often impersonating banks, government, or tech support (NCSC, 2024).",
                    Topic = "Phishing"
                },
                // 3-2-1 backup rule (US-CERT, 2012)
                new QuizQuestion {
                    QuestionText = "The 3-2-1 backup rule means 3 copies, 2 different media, 1 off-site.",
                    Options = null,
                    CorrectIndex = 0, // True
                    Explanation = "Correct! This rule protects against ransomware, hardware failure, fire, and theft simultaneously (US-CERT, 2012).",
                    Topic = "Backups"
                },
                // Passphrases > short complex passwords (NIST, 2020)
                new QuizQuestion {
                    QuestionText = "Which of these is the strongest password?",
                    Options = new List<string> { "P@ssw0rd!", "MyDog123", "correct-horse-battery-staple", "abcd1234" },
                    CorrectIndex = 2,
                    Explanation = "A long passphrase of unrelated words is exponentially harder to crack than a short 'complex' password. Length beats complexity (NIST, 2020).",
                    Topic = "Passwords"
                },
            };
        }

        public QuizQuestion CurrentQuestion =>
            (CurrentQuestionIndex >= 0 && CurrentQuestionIndex < Questions.Count)
                ? Questions[CurrentQuestionIndex]
                : Questions[0];

        public void StartQuiz()
        {
            CurrentQuestionIndex = 0;
            Score = 0;
            IsQuizActive = true;
            // Fire the event so the UI redraws — observer pattern
            // (Microsoft Learn, 2025k).
            StateChanged?.Invoke(this, EventArgs.Empty);
        }

        public void AbortQuiz()
        {
            IsQuizActive = false;
            CurrentQuestionIndex = 0;
            Score = 0;
            StateChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Submit an answer by index (0..n-1 for MC, 0=True/1=False for T/F).
        /// Returns a result object the UI can use to show feedback.
        /// </summary>
        public AnswerResult SubmitAnswer(int chosenIndex)
        {
            var q = CurrentQuestion;
            bool correct = chosenIndex == q.CorrectIndex;
            if (correct) Score++;

            string correctText = q.IsTrueFalse
                ? (q.CorrectIndex == 0 ? "True" : "False")
                : (q.Options != null && q.CorrectIndex >= 0 && q.CorrectIndex < q.Options.Count
                    ? q.Options[q.CorrectIndex]
                    : "");

            CurrentQuestionIndex++;
            bool finished = CurrentQuestionIndex >= Questions.Count;
            string grade = string.Empty;
            if (finished)
            {
                IsQuizActive = false;
                double pct = (double)Score / Questions.Count;
                grade = pct >= 0.8 ? "🏆 Cybersecurity Pro! Excellent work."
                      : pct >= 0.6 ? "👍 Solid — you know your basics. Keep going!"
                      : pct >= 0.4 ? "📘 Not bad, but worth brushing up on the topics you missed."
                                   : "📚 Keep learning to stay safe online — review the explanations and try again.";
            }

            StateChanged?.Invoke(this, EventArgs.Empty);

            return new AnswerResult
            {
                IsCorrect         = correct,
                CorrectAnswerText = correctText,
                Explanation       = q.Explanation,
                ScoreSoFar        = Score,
                QuestionNumber    = CurrentQuestionIndex,         // already incremented = number just answered
                TotalQuestions    = Questions.Count,
                IsQuizFinished    = finished,
                FinalGrade        = grade
            };
        }

        /// <summary>
        /// Process a chat-style answer string ("true", "2", "b", etc.).
        /// Used by the NLP layer so users can answer with natural input
        /// (Microsoft Learn, 2025x).
        /// </summary>
        public int? ParseChatAnswer(string input)
        {
            input = input.Trim().ToLowerInvariant();
            var q = CurrentQuestion;

            if (q.IsTrueFalse)
            {
                if (input == "true" || input == "t" || input == "yes" || input == "y") return 0;
                if (input == "false" || input == "f" || input == "no" || input == "n") return 1;
            }
            else
            {
                // Accept "1", "2", "3", "4" or "a", "b", "c", "d"
                if (int.TryParse(input, out int n) && q.Options != null && n >= 1 && n <= q.Options.Count)
                    return n - 1;
                if (input.Length == 1 && q.Options != null)
                {
                    int idx = input[0] - 'a';
                    if (idx >= 0 && idx < q.Options.Count) return idx;
                }
            }
            return null;
        }
    }
}

/*
============================================================
REFERENCES — Core/QuizEngine.cs
============================================================
CISA — Cybersecurity & Infrastructure Security Agency (2024)
Phishing Guidance: Stopping the Attack Cycle at Phase One.
Available at: https://www.cisa.gov/resources-tools/resources/phishing-guidance
(Accessed: 16 June 2026).

Google Security (2019) New Research: How Effective is Basic Account Hygiene
at Preventing Hijacking. Available at:
https://security.googleblog.com/2019/05/new-research-how-effective-is-basic.html
(Accessed: 16 June 2026).

Microsoft Learn (2025k) Events (C# Programming Guide).
Available at: https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/events/
(Accessed: 16 June 2026).

Microsoft Learn (2025x) Int32.TryParse Method.
Available at: https://learn.microsoft.com/en-us/dotnet/api/system.int32.tryparse
(Accessed: 16 June 2026).

Mozilla (2024) An Overview of HTTPS. MDN Web Docs.
Available at: https://developer.mozilla.org/en-US/docs/Web/Security/Transport_Layer_Security
(Accessed: 16 June 2026).

NCSC — UK National Cyber Security Centre (2024) Phishing Attacks: Defending
your Organisation. Available at: https://www.ncsc.gov.uk/guidance/phishing
(Accessed: 16 June 2026).

NIST — National Institute of Standards and Technology (2020)
Digital Identity Guidelines (SP 800-63B).
Available at: https://pages.nist.gov/800-63-3/sp800-63b.html
(Accessed: 16 June 2026).

US-CERT (2012) Data Backup Options. Carnegie Mellon University.
Available at: https://www.cisa.gov/sites/default/files/publications/data_backup_options.pdf
(Accessed: 16 June 2026).
============================================================
*/
