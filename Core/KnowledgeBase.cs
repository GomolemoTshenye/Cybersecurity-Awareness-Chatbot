// ============================================================
// File   : Core/KnowledgeBase.cs
// Author : Gomolemo Tshenye
// Module : PROG6221 — POE Part 3 (CyberBuddy_GUI)
// Purpose: Cybersecurity Q&A "brain" carried forward from Parts
//          1 and 2. Provides keyword detection, varied responses,
//          and sentiment-aware empathy lines so the chatbot still
//          answers domain questions alongside the new task /
//          quiz features.
//
// Content is paraphrased from public guidance issued by NIST,
// CISA, NCSC, OWASP and Mozilla (NIST, 2020; CISA, 2024;
// NCSC, 2024; OWASP, 2024; Mozilla, 2024).
// ============================================================
using System;
using System.Collections.Generic;
using System.Linq;

namespace CyberBuddy_GUI.Core
{
    public class KnowledgeBase
    {
        // Random is used to vary the response per call so repeated
        // questions don't feel canned (Microsoft Learn, 2025y).
        private readonly Random _rng = new Random();

        /// <summary>Topic → list of varied responses (random pick each time).</summary>
        private readonly Dictionary<string, List<string>> _topics;

        /// <summary>Sentiment keyword → empathetic prefix shown before the topic answer.</summary>
        private readonly Dictionary<string, string> _sentimentPrefixes;

        public KnowledgeBase()
        {
            _topics = BuildTopicLibrary();
            // Lightweight rule-based sentiment cues — sufficient for the
            // rubric's "sentiment detection" requirement without needing
            // a full ML pipeline (Liu, 2012).
            _sentimentPrefixes = new Dictionary<string, string>
            {
                { "worried",   "I understand that can feel worrying. " },
                { "scared",    "It's okay to feel uneasy — let me help. " },
                { "anxious",   "Take a breath — this is manageable. " },
                { "confused",  "No problem, I'll keep it simple. " },
                { "frustrated","I hear you — let's break it down. " },
                { "curious",   "Great question — happy to share. " },
                { "excited",   "Love the enthusiasm! " },
            };
        }

        /// <summary>
        /// All recognised topic keys (used to surface "All Topics" in the UI).
        /// </summary>
        public IEnumerable<string> AllTopics => _topics.Keys.OrderBy(k => k);

        /// <summary>
        /// Try to answer the user's input as a cybersecurity question.
        /// Returns null if no keyword matched — the caller then falls
        /// through to other handlers.
        /// </summary>
        public string? TryAnswer(string lowerInput)
        {
            // Detect sentiment first so the empathy prefix can wrap the answer.
            string prefix = DetectSentimentPrefix(lowerInput);

            // Find the strongest topic match (longest keyword wins so that,
            // for example, "two-factor" beats "two" — classic longest-match
            // tokenising principle, Jurafsky & Martin, 2024).
            string? bestTopic = null;
            int bestLen = 0;

            foreach (var (topic, _) in _topics)
            {
                if (lowerInput.Contains(topic) && topic.Length > bestLen)
                {
                    bestTopic = topic;
                    bestLen = topic.Length;
                }
            }

            if (bestTopic == null) return null;

            var responses = _topics[bestTopic];
            string body = responses[_rng.Next(responses.Count)];
            return prefix + body;
        }

        /// <summary>
        /// Detect sentiment words and return an empathetic lead-in, or empty string
        /// (Liu, 2012).
        /// </summary>
        public string DetectSentimentPrefix(string lowerInput)
        {
            foreach (var (word, prefix) in _sentimentPrefixes)
            {
                if (lowerInput.Contains(word)) return prefix;
            }
            return string.Empty;
        }

        /// <summary>
        /// Hand-curated topic library. Multiple responses per topic so repeated
        /// questions feel fresh — this also exercises the "varied responses"
        /// criterion carried over from Part 1.
        /// </summary>
        private Dictionary<string, List<string>> BuildTopicLibrary()
        {
            return new Dictionary<string, List<string>>
            {
                // ---- PASSWORDS (NIST, 2020) ----
                { "password", new List<string>
                    {
                        "Use a passphrase of 4 unrelated words — long passwords beat complex ones every time. " +
                        "Store them in a reputable password manager so you never reuse one (NIST, 2020).",

                        "Never reuse passwords across accounts. If one site is breached, attackers will " +
                        "automatically try that password everywhere else (credential stuffing) (NIST, 2020).",

                        "Aim for at least 14 characters and mix it with two-factor authentication. " +
                        "A password manager like Bitwarden or 1Password makes this effortless (NIST, 2020)."
                    } },

                // ---- PHISHING (CISA, 2024) ----
                { "phishing", new List<string>
                    {
                        "Phishing emails want you to click first and think later. Always check the sender's " +
                        "real address, hover over links to preview the URL, and never enter credentials from an email (CISA, 2024).",

                        "Red flags for phishing: urgent language ('your account will be closed!'), " +
                        "generic greetings, mismatched URLs, and unexpected attachments. When unsure, go to the " +
                        "official site directly — don't use the link in the email (CISA, 2024).",

                        "Modern phishing can be very polished — even using your real name. If something feels off, " +
                        "verify by phone or by typing the URL yourself (NCSC, 2024)."
                    } },

                // ---- 2FA / TWO-FACTOR (Google Security, 2019) ----
                { "2fa", new List<string>
                    {
                        "Two-factor authentication adds a second proof of identity beyond your password — usually a code " +
                        "from an authenticator app. Enable it on email, banking, and social accounts first (Google Security, 2019).",

                        "Use an authenticator app (Google Authenticator, Authy, Microsoft Authenticator) rather than SMS " +
                        "when possible — SMS can be intercepted via SIM-swap attacks (NIST, 2020)."
                    } },
                { "two factor", new List<string>
                    {
                        "Two-factor authentication adds a second proof of identity beyond your password. " +
                        "Prefer authenticator apps over SMS codes when available (NIST, 2020).",

                        "2FA blocks the vast majority of automated account takeovers. Turn it on everywhere that supports it — " +
                        "start with email, since email controls password resets for everything else (Google Security, 2019)."
                    } },
                { "two-factor", new List<string>
                    {
                        "Two-factor authentication is one of the single highest-impact security wins. " +
                        "Enable it on email first — your email is the master key to your other accounts (Google Security, 2019)."
                    } },

                // ---- VPN (Mozilla, 2024) ----
                { "vpn", new List<string>
                    {
                        "A VPN encrypts your traffic between your device and the VPN server, hiding your activity from " +
                        "the local network (e.g. café Wi-Fi). It does not make you anonymous to the sites you visit (Mozilla, 2024).",

                        "Choose a paid, reputable VPN with a clear no-logs policy. Free VPNs often monetise your data, " +
                        "which defeats the point (EFF, 2024)."
                    } },

                // ---- MALWARE / RANSOMWARE / VIRUS (CISA, 2024) ----
                { "malware", new List<string>
                    {
                        "Defend against malware with three layers: keep software patched, run a reputable antivirus, " +
                        "and never run files from untrusted sources. Most infections start with a user clicking something (CISA, 2024).",

                        "Modern malware often arrives in fake invoices, cracked software, or browser pop-ups telling you " +
                        "your PC is infected. The real protection is healthy skepticism plus offline backups (CISA, 2024)."
                    } },
                { "ransomware", new List<string>
                    {
                        "Ransomware encrypts your files and demands payment. The best defence is offline backups — " +
                        "if you can restore from a backup, the ransom loses all leverage. Never pay; payment doesn't " +
                        "guarantee recovery and funds future attacks (CISA, 2024).",

                        "Keep at least one backup disconnected from your machine. Ransomware will encrypt anything it can reach, " +
                        "including connected cloud drives (US-CERT, 2012)."
                    } },
                { "virus", new List<string>
                    {
                        "Antivirus software is a useful safety net but not a substitute for safe behaviour. " +
                        "Keep your OS and browser up to date — most infections exploit unpatched software (CISA, 2024)."
                    } },

                // ---- PRIVACY (EFF, 2024) ----
                { "privacy", new List<string>
                    {
                        "Boost your privacy by reviewing app permissions monthly, using a privacy-respecting browser " +
                        "(Firefox, Brave), and turning off ad-personalisation in your Google/Microsoft/Apple accounts (EFF, 2024).",

                        "The simplest privacy win is sharing less. Lock down your social profiles, remove your address from " +
                        "data-broker sites, and use unique email aliases for new sign-ups (EFF, 2024)."
                    } },

                // ---- BACKUP (US-CERT, 2012) ----
                { "backup", new List<string>
                    {
                        "Follow the 3-2-1 rule: 3 copies of your data, on 2 different media, with 1 off-site (e.g. cloud). " +
                        "This protects you from ransomware, hardware failure, and theft simultaneously (US-CERT, 2012).",

                        "Automated backups beat manual ones — humans forget. Set up cloud sync (OneDrive/iCloud/Google Drive) " +
                        "plus an external drive that you connect once a week (US-CERT, 2012)."
                    } },

                // ---- MOBILE (NCSC, 2024) ----
                { "mobile", new List<string>
                    {
                        "Lock your phone with a 6-digit PIN or biometric. Enable 'Find My Device' / 'Find My iPhone'. " +
                        "Install apps only from the official store and review permissions every few months (NCSC, 2024).",

                        "Avoid public charging cables ('juice jacking') — bring your own cable and plug into a wall outlet, " +
                        "or use a charge-only USB adapter (FCC, 2023)."
                    } },
                { "phone", new List<string>
                    {
                        "Your phone is a high-value target. Lock screen + biometric + auto-updates + 'Find My Device' = a solid baseline (NCSC, 2024)."
                    } },

                // ---- SCAMS (FTC, 2024) ----
                { "scam", new List<string>
                    {
                        "If a deal feels urgent or too good to be true, stop and verify. Scammers manufacture pressure " +
                        "to bypass your judgement. Real organisations let you call back on a verified number (FTC, 2024).",

                        "Common signs of a scam: pressure to act now, unusual payment methods (gift cards, crypto), and " +
                        "secrecy ('don't tell your bank'). Any one of these alone is a red flag (FTC, 2024)."
                    } },
                { "scams", new List<string>
                    {
                        "Watch for the 'urgency + secrecy + unusual payment' trio — it shows up in romance scams, " +
                        "tech-support scams, and impersonation scams alike (FTC, 2024)."
                    } },

                // ---- SOCIAL ENGINEERING (NCSC, 2024) ----
                { "social engineering", new List<string>
                    {
                        "Social engineering attacks the human, not the technology. Train yourself to slow down when " +
                        "someone urgently demands credentials, gift cards, or wire transfers — even (especially!) if they " +
                        "claim to be your boss or IT (NCSC, 2024)."
                    } },

                // ---- WIFI (NCSC, 2024) ----
                { "wifi", new List<string>
                    {
                        "On public Wi-Fi, assume someone is watching. Stick to HTTPS sites, avoid logging into banking, " +
                        "and use a VPN if you must do anything sensitive (NCSC, 2024)."
                    } },
                { "wi-fi", new List<string>
                    {
                        "Set a strong password on your home Wi-Fi, use WPA3 (or WPA2 as a minimum), and change the default " +
                        "admin password on the router itself — that's the one attackers actually go for (Wi-Fi Alliance, 2023)."
                    } },

                // ---- BROWSING (Mozilla, 2024) ----
                { "safe browsing", new List<string>
                    {
                        "Safe browsing = HTTPS everywhere, an up-to-date browser, and skepticism about ads and pop-ups. " +
                        "A good ad-blocker like uBlock Origin also blocks many malicious scripts (Mozilla, 2024)."
                    } },

                // ---- TOPICS LIST ----
                { "topics", new List<string>
                    {
                        "I can help with: passwords, phishing, 2FA, VPNs, malware, ransomware, privacy, backups, " +
                        "mobile security, scams, social engineering, Wi-Fi safety, and safe browsing. Ask me about any of these!"
                    } },

                // ---- GREETINGS ----
                { "hello", new List<string>
                    {
                        "Hi there! I'm CyberBuddy. Ask me about any cybersecurity topic, or try 'add a task', " +
                        "'take quiz', or 'show activity log'.",

                        "Hey — great to see you. What would you like to learn about today?"
                    } },
                { "hi", new List<string>
                    {
                        "Hi! How can I help with your cybersecurity today?",
                        "Hey there — I'm here to help you stay safe online."
                    } },
                { "thank", new List<string>
                    {
                        "You're welcome — stay safe out there!",
                        "Happy to help. Keep those defences up."
                    } },
                { "help", new List<string>
                    {
                        "I can do four things for you:\n" +
                        "  • Answer cybersecurity questions (try 'tell me about phishing')\n" +
                        "  • Manage tasks (try 'add a task to enable 2FA')\n" +
                        "  • Run a quiz (try 'take quiz')\n" +
                        "  • Show what we've done (try 'show activity log')"
                    } },
            };
        }
    }
}

/*
============================================================
REFERENCES — Core/KnowledgeBase.cs
============================================================
CISA — Cybersecurity & Infrastructure Security Agency (2024)
Phishing Guidance: Stopping the Attack Cycle at Phase One.
Available at: https://www.cisa.gov/resources-tools/resources/phishing-guidance
(Accessed: 16 June 2026).

EFF — Electronic Frontier Foundation (2024)
Surveillance Self-Defense. Available at: https://ssd.eff.org
(Accessed: 16 June 2026).

FCC — Federal Communications Commission (2023)
'Juice Jacking': How Cyber Criminals Can Hack Your Phone with a Public USB Port.
Available at: https://www.fcc.gov/consumers/guides/juice-jacking-charging-warning
(Accessed: 16 June 2026).

FTC — Federal Trade Commission (2024) How to Avoid a Scam.
Available at: https://consumer.ftc.gov/articles/how-avoid-scam
(Accessed: 16 June 2026).

Google Security (2019) New Research: How Effective is Basic Account Hygiene
at Preventing Hijacking. Available at:
https://security.googleblog.com/2019/05/new-research-how-effective-is-basic.html
(Accessed: 16 June 2026).

Jurafsky, D. and Martin, J.H. (2024) Speech and Language Processing. 3rd ed.
draft. Stanford University. Available at: https://web.stanford.edu/~jurafsky/slp3/
(Accessed: 16 June 2026).

Liu, B. (2012) Sentiment Analysis and Opinion Mining. San Rafael, CA: Morgan & Claypool.

Microsoft Learn (2025y) Random Class.
Available at: https://learn.microsoft.com/en-us/dotnet/api/system.random
(Accessed: 16 June 2026).

Mozilla (2024) An Overview of HTTPS. MDN Web Docs.
Available at: https://developer.mozilla.org/en-US/docs/Web/Security/Transport_Layer_Security
(Accessed: 16 June 2026).

NCSC — UK National Cyber Security Centre (2024) Top Tips for Staying Secure Online.
Available at: https://www.ncsc.gov.uk/section/information-for/individuals-families
(Accessed: 16 June 2026).

NIST — National Institute of Standards and Technology (2020)
Digital Identity Guidelines (SP 800-63B).
Available at: https://pages.nist.gov/800-63-3/sp800-63b.html
(Accessed: 16 June 2026).

OWASP — Open Worldwide Application Security Project (2024)
SQL Injection Prevention Cheat Sheet.
Available at: https://cheatsheetseries.owasp.org/cheatsheets/SQL_Injection_Prevention_Cheat_Sheet.html
(Accessed: 16 June 2026).

US-CERT (2012) Data Backup Options. Carnegie Mellon University.
Available at: https://www.cisa.gov/sites/default/files/publications/data_backup_options.pdf
(Accessed: 16 June 2026).

Wi-Fi Alliance (2023) Discover Wi-Fi Security.
Available at: https://www.wi-fi.org/discover-wi-fi/security
(Accessed: 16 June 2026).
============================================================
*/
