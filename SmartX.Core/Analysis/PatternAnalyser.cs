namespace SmartX.Core.Analysis;

/// <summary>
/// learns which user actions tend to follow other observations inside a sliding time window
/// </summary>
public class PatternAnalyser
{
    #region Fields

    private readonly Dictionary<string, Dictionary<string, int>> Transitions = new Dictionary<string, Dictionary<string, int>>();
    private readonly Dictionary<string, int> ContextOccurrences = new Dictionary<string, int>();
    private readonly Dictionary<string, string> LabelsByToken = new Dictionary<string, string>();
    private readonly Queue<WindowEntry> RecentWindow = new Queue<WindowEntry>();
    private readonly TimeSpan Window;
    private readonly object SyncRoot = new object();
    private int Observed;

    #endregion

    #region Properties

    // observed count
    public int ObservedCount
    {
        get
        {
            lock (this.SyncRoot)
            {
                return this.Observed;
            }
        }
    }

    #endregion

    #region Constructors

    // initialises a new pattern analyser with the sliding window length
    public PatternAnalyser(TimeSpan window)
    {
        this.Window = window;
    }

    #endregion

    #region Methods

    //------------------------------
    // this method learns from one observation which must arrive in time order
    public void Observe(ActionObservation observation)
    {

        lock (this.SyncRoot)
        {
            this.Observed++;
            this.LabelsByToken[observation.Token] = observation.Label;

            // this loop drops observations that have slid out of the time window from the front of the queue
            while (this.RecentWindow.Count > 0 && observation.OccurredUtc - this.RecentWindow.Peek().OccurredUtc > this.Window)
            {
                this.RecentWindow.Dequeue();
            }

            // this if statement only learns followers that a person chose, alerts are contexts but never suggestions
            if (observation.IsUserAction)
            {
                foreach (WindowEntry context in this.RecentWindow)
                {
                    if (context.Token == observation.Token)
                    {
                        continue;
                    }

                    // this if statement uses the set so one context occurrence votes once per follower
                    if (!context.CountedFollowers.Add(observation.Token))
                    {
                        continue;
                    }

                    if (!this.Transitions.TryGetValue(context.Token, out Dictionary<string, int>? followers))
                    {
                        followers = new Dictionary<string, int>();
                        this.Transitions[context.Token] = followers;
                    }

                    followers.TryGetValue(observation.Token, out int count);
                    followers[observation.Token] = count + 1;
                }
            }

            this.ContextOccurrences.TryGetValue(observation.Token, out int occurrences);
            this.ContextOccurrences[observation.Token] = occurrences + 1;
            this.RecentWindow.Enqueue(new WindowEntry(observation.Token, observation.OccurredUtc));
        }

    }

    //------------------------------
    // this method ranks the followers of the given contexts
    // returns the best suggestions highest score first
    public List<PatternSuggestion> Suggest(IReadOnlyList<KeyValuePair<string, double>> contexts, HashSet<string> excludedTokens, int top, int minSupport)
    {

        Dictionary<string, PatternSuggestion> best = new Dictionary<string, PatternSuggestion>();

        lock (this.SyncRoot)
        {
            for (int i = 0; i < contexts.Count; i++)
            {
                string contextToken = contexts[i].Key;
                double weight = contexts[i].Value;

                if (!this.Transitions.TryGetValue(contextToken, out Dictionary<string, int>? followers)
                    || !this.ContextOccurrences.TryGetValue(contextToken, out int occurrences)
                    || occurrences == 0)
                {
                    continue;
                }

                foreach (KeyValuePair<string, int> follower in followers)
                {
                    // this if statement drops weak patterns and actions the caller wants hidden
                    if (follower.Value < minSupport || excludedTokens.Contains(follower.Key))
                    {
                        continue;
                    }

                    double score = weight * follower.Value / occurrences;

                    // this if statement keeps the strongest reason when several contexts point at the same action
                    if (!best.TryGetValue(follower.Key, out PatternSuggestion? existing) || score > existing.Score)
                    {
                        best[follower.Key] = new PatternSuggestion
                        {
                            Token = follower.Key,
                            Label = this.LabelFor(follower.Key),
                            Score = Math.Round(score, 3),
                            SupportCount = follower.Value,
                            ContextOccurrences = occurrences,
                            BasedOnToken = contextToken,
                            BasedOnLabel = this.LabelFor(contextToken)
                        };
                    }
                }
            }
        }

        return TakeTop(best.Values, top);

    }

    //------------------------------
    // this method lists the strongest learned transitions for transparency
    // returns up to take patterns ranked by how often they happened
    public List<PatternSuggestion> GetTopPatterns(int take)
    {

        List<PatternSuggestion> candidates = new List<PatternSuggestion>();

        lock (this.SyncRoot)
        {
            foreach (KeyValuePair<string, Dictionary<string, int>> transition in this.Transitions)
            {
                string contextToken = transition.Key;
                this.ContextOccurrences.TryGetValue(contextToken, out int occurrences);

                foreach (KeyValuePair<string, int> follower in transition.Value)
                {
                    candidates.Add(new PatternSuggestion
                    {
                        Token = follower.Key,
                        Label = this.LabelFor(follower.Key),
                        Score = follower.Value,
                        SupportCount = follower.Value,
                        ContextOccurrences = occurrences,
                        BasedOnToken = contextToken,
                        BasedOnLabel = this.LabelFor(contextToken)
                    });
                }
            }
        }

        return TakeTop(candidates, take);

    }

    #endregion

    #region Helpers

    //------------------------------
    // this helper method keeps the highest scores using a min heap capped at the requested size
    // returns the kept suggestions ordered highest score first
    private static List<PatternSuggestion> TakeTop(IEnumerable<PatternSuggestion> candidates, int top)
    {

        PriorityQueue<PatternSuggestion, double> heap = new PriorityQueue<PatternSuggestion, double>();
        foreach (PatternSuggestion candidate in candidates)
        {
            heap.Enqueue(candidate, candidate.Score);

            // this if statement evicts the weakest candidate so the heap never grows past top
            if (heap.Count > top)
            {
                heap.Dequeue();
            }
        }

        List<PatternSuggestion> result = new List<PatternSuggestion>(heap.Count);
        while (heap.TryDequeue(out PatternSuggestion? suggestion, out double _))
        {
            result.Add(suggestion);
        }

        result.Reverse();
        return result;

    }

    //------------------------------
    // this helper method returns the human readable label for a token
    // returns the label or the token when no label was recorded
    private string LabelFor(string token)
    {

        if (this.LabelsByToken.TryGetValue(token, out string? label))
        {
            return label;
        }

        return token;

    }

    #endregion

    /// <summary>
    /// one observation still inside the sliding window
    /// </summary>
    private class WindowEntry
    {
        public string Token { get; }
        public DateTime OccurredUtc { get; }
        public HashSet<string> CountedFollowers { get; } = new HashSet<string>();

        // initialises a new window entry
        public WindowEntry(string token, DateTime occurredUtc)
        {
            this.Token = token;
            this.OccurredUtc = occurredUtc;
        }
    }
}
//------------------------------EOF------------------------------\\
