namespace blackjackTester
{


    internal class Program
    {
        static void Main(string[] args)
        {
            int numberOfSimulations = 100000;
            long endValue = 0;
            long totalMoneyWagered = 0;
            long totalNetProfit = 0;
            long totalHandsPlayed = 0;

            for (int i = 0; i < numberOfSimulations; i++)
            {
                int numberOfDecks = 6;
                int totalCards = 52 * numberOfDecks;
                int startingMoney = 10000;
                int currentMoney = startingMoney;

                int shuffleThreshold = totalCards - (52 * 4);
                int cardCounter = totalCards - 1;

                List<Card> playerHand = new List<Card>();
                List<Card> dealerHand = new List<Card>();

                Card[] shoe = DeckGenerator(numberOfDecks);
                ShuffleDeck(shoe);

                while (true)
                {
                    if (cardCounter < shuffleThreshold)
                    {
                        endValue = endValue + currentMoney;
                        totalNetProfit += (currentMoney - startingMoney);
                        break;
                    }

                    int wageredThisHand;
                    (cardCounter, currentMoney, wageredThisHand) = PlayHand(playerHand, dealerHand, shoe, cardCounter, currentMoney);

                    totalMoneyWagered += wageredThisHand;
                    totalHandsPlayed++;
                }
            }

            double averageValue = (double)endValue / numberOfSimulations;

            //Calculate Expected Value in percentage and per hand
            double evPercentage = ((double)totalNetProfit / totalMoneyWagered) * 100;
            double evPerHand = (double)totalNetProfit / totalHandsPlayed;

            Console.WriteLine($"mean money at the end: {averageValue:F2}");
            Console.WriteLine($"total number of played hands: {totalHandsPlayed:N0}");
            Console.WriteLine($"total money bet: {totalMoneyWagered:N0}");
            Console.WriteLine($"total profit: {totalNetProfit:N0}");
            Console.WriteLine("-------------------------------------------------");
            Console.WriteLine($"EXPECTED VALUE (%): {evPercentage:F4}%");
            Console.WriteLine($"EXPECTED VALUE (unit per hand): {evPerHand:F4}");
        }

        private static Card[] DeckGenerator(int numberOfDecks)
        {
            
            Card[] deck = new Card[52 * numberOfDecks];

            String[] suit = new string[] { "Hearts", "Diamonds", "Clubs", "Spades" };
            String[] rank = new string[] { "2", "3", "4", "5", "6", "7", "8", "9", "10", "Jack", "Queen", "King", "Ace" };
            int[] numericValue = new int[] { 2, 3, 4, 5, 6, 7, 8, 9, 10, 10, 10, 10, 11 };

            int counter = 0;

            //Cycle to create the shoe with the specified number of decks
            for (int d = 0; d < numberOfDecks; d++)
            {
                for (int i = 0; i < 4; i++)
                {
                    for (int j = 0; j < 13; j++)
                    {
                        Card card = new Card();
                        card.setSuit(suit[i]);
                        card.setRank(rank[j]);
                        card.setNumericValue(numericValue[j]);

                        deck[counter] = card;
                        counter++;
                    }
                }
            }

            return deck;
        }

        private static void ShuffleDeck(Card[] deck)
        {
            Random random = new Random();
            for (int i = deck.Length - 1; i > 0; i--)
            {
                int j = random.Next(0, i + 1);
                Card temp = deck[i];
                deck[i] = deck[j];
                deck[j] = temp;
            }
        }

        private static (int cardCounter, int currentMoney, int amountWagered) PlayHand(List<Card> playerHand, List<Card> dealerHand, Card[] deck, int cardCounter, int currentMoney)
        {
            //Calculate the true count based on the cards that have already been dealt
            int runningCount = 0;
    
            for (int i = deck.Length - 1; i > cardCounter; i--)
            {
                runningCount += GetHiLoValue(deck[i]);
            }
            
            double decksRemaining = (cardCounter + 1) / 52.0;

            int trueCount = (int)Math.Floor(runningCount / decksRemaining);

            //WINGING: if the true count is very negative, we skip the hand to avoid losing money in unfavorable conditions. This is a common "winging" technique used by card counters to minimize losses when the count is bad.
            if (trueCount < -1)
            {
                return (0, currentMoney, 0);
            }

            
            int bet = 10; //minimum bet standard

            if (trueCount == 1) bet = 20;
            else if (trueCount == 2) bet = 40;
            else if (trueCount == 3) bet = 80;
            else if (trueCount >= 4) bet = 120;

            //distribute the initial cards
            playerHand.Clear();
            dealerHand.Clear();

            dealerHand.Add(deck[cardCounter--]);
            dealerHand.Add(deck[cardCounter--]);
            playerHand.Add(deck[cardCounter--]);
            playerHand.Add(deck[cardCounter--]);

            bool playerHasBlackjack = (GetTotalValue(playerHand) == 21);
            bool dealerHasBlackjack = (GetTotalValue(dealerHand) == 21);

            if (playerHasBlackjack || dealerHasBlackjack)
            {
                if (playerHasBlackjack && !dealerHasBlackjack)
                {
                    currentMoney = currentMoney + (int)(bet * 1.5);
                }
                else if (!playerHasBlackjack && dealerHasBlackjack)
                {
                    currentMoney = currentMoney - bet;
                }

                return (cardCounter, currentMoney, bet);
            }

            //Controls multiple hands in case of split
            List<List<Card>> handsToPlay = new List<List<Card>>();
            List<int> bets = new List<int>();

            handsToPlay.Add(playerHand);
            bets.Add(bet);

            if (GetBasicStrategyAction(playerHand, dealerHand[0], true) == 'P')
            {

                List<Card> hand1 = new List<Card> { playerHand[0], deck[cardCounter--] };
                List<Card> hand2 = new List<Card> { playerHand[1], deck[cardCounter--] };

                handsToPlay.Clear();
                handsToPlay.Add(hand1);
                handsToPlay.Add(hand2);

                bets.Clear();
                bets.Add(bet);
                bets.Add(bet);
            }

            for (int i = 0; i < handsToPlay.Count; i++)
            {
                List<Card> currentHand = handsToPlay[i];
                bool isStanding = false;

                if (handsToPlay.Count == 2 && currentHand[0].getRank() == "Ace")
                {
                    isStanding = true;
                }

                while (!isStanding && GetTotalValue(currentHand) < 21)
                {

                    char action = GetBasicStrategyAction(currentHand, dealerHand[0], false);

                    if (action == 'S')
                    {
                        isStanding = true;
                    }
                    else if (action == 'H')
                    {
                        currentHand.Add(deck[cardCounter--]);
                    }
                    else if (action == 'D')
                    {
                        if (currentHand.Count == 2)
                        {
                            bets[i] = bets[i] * 2;
                            currentHand.Add(deck[cardCounter--]);
                            isStanding = true;
                        }
                        else
                        {
                            currentHand.Add(deck[cardCounter--]);
                        }
                    }
                }
            }

            bool playerStillAlive = false;
            foreach (var h in handsToPlay)
            {
                if (GetTotalValue(h) <= 21) playerStillAlive = true;
            }

            if (playerStillAlive)
            {
                while (GetTotalValue(dealerHand) < 17)
                {
                    dealerHand.Add(deck[cardCounter--]);
                }
            }

            int totalWageredThisRound = 0;
            int dealerTotal = GetTotalValue(dealerHand);

            for (int i = 0; i < handsToPlay.Count; i++)
            {
                int b = bets[i];
                totalWageredThisRound += b;
                int pTotal = GetTotalValue(handsToPlay[i]);

                if (pTotal > 21)
                {
                    currentMoney -= b; // Busted
                }
                else if (dealerTotal > 21 || pTotal > dealerTotal)
                {
                    currentMoney += b; // Win
                }
                else if (pTotal < dealerTotal)
                {
                    currentMoney -= b; // Loss
                }
            }

            return (cardCounter, currentMoney, totalWageredThisRound);
        }
        private static int GetTotalValue(List<Card> hand)
        {
            int total = 0;
            int aces = 0;

            foreach (Card card in hand)
            {
                int val = card.getNumericValue();
                total += val;
                if (val == 11)
                {
                    aces++;
                }
            }

            while (total > 21 && aces > 0)
            {
                total -= 10;
                aces--;
            }

            return total;
        }

        private static int GetHiLoValue(Card card)
        {
            int val = card.getNumericValue();

            if (val >= 2 && val <= 6) return 1;       // Low cards = +1
            if (val >= 10 && val <= 11) return -1;    // 10, Figure and Aces = -1

            return 0;                                 // 7, 8, 9 = 0
        }

        private static bool IsSoftHand(List<Card> hand)
        {
            int total = 0;
            int aces = 0;
            foreach (Card card in hand)
            {
                int val = card.getNumericValue();
                total += val;
                if (val == 11) aces++;
            }

            while (total > 21 && aces > 0)
            {
                total -= 10;
                aces--;
            }
            return aces > 0; 
        }

        
        private static char GetBasicStrategyAction(List<Card> playerHand, Card dealerUpcard, bool canSplit = true)
        {
            int playerTotal = GetTotalValue(playerHand);
            int dealerValue = dealerUpcard.getNumericValue();
            bool isSoft = IsSoftHand(playerHand);

            if (playerTotal >= 21) return 'S';

            //Controls the possibility of splitting pairs
            if (canSplit && playerHand.Count == 2 && playerHand[0].getRank() == playerHand[1].getRank())
            {
                string rank = playerHand[0].getRank();

                if (rank == "Ace" || rank == "8") return 'P'; // Splitta sempre Assi e 8
                if (playerHand[0].getNumericValue() == 10) return 'S'; // Mai splittare 10 o Figure
                if (rank == "9") return (dealerValue == 7 || dealerValue >= 10) ? 'S' : 'P';
                if (rank == "7") return (dealerValue >= 2 && dealerValue <= 7) ? 'P' : 'H';
                if (rank == "6") return (dealerValue >= 2 && dealerValue <= 6) ? 'P' : 'H';
                if (rank == "5") return (dealerValue >= 2 && dealerValue <= 9) ? 'D' : 'H'; // I 5 si raddoppiano, non si splittano
                if (rank == "4") return (dealerValue == 5 || dealerValue == 6) ? 'P' : 'H';
                if (rank == "2" || rank == "3") return (dealerValue >= 2 && dealerValue <= 7) ? 'P' : 'H';
            }

            // Controls the actions for soft hands (hands that contain an Ace counted as 11)
            if (isSoft)
            {
                if (playerTotal >= 19) return 'S';

                if (playerTotal == 18)
                {
                    //Double if dealer shows 3-6, otherwise hit if dealer shows 9, 10 or Ace, else stand
                    if (dealerValue >= 3 && dealerValue <= 6) return 'D';
                    if (dealerValue >= 9) return 'H';
                    return 'S';
                }

                if (playerTotal == 17 && dealerValue >= 3 && dealerValue <= 6) return 'D';
                if ((playerTotal == 15 || playerTotal == 16) && dealerValue >= 4 && dealerValue <= 6) return 'D';
                if ((playerTotal == 13 || playerTotal == 14) && dealerValue >= 5 && dealerValue <= 6) return 'D';

                return 'H';
            }

            //Controls the actions for hard hands (hands without an Ace counted as 11)
            if (playerTotal <= 8) return 'H';
            if (playerTotal == 9) return (dealerValue >= 3 && dealerValue <= 6) ? 'D' : 'H';
            if (playerTotal == 10) return (dealerValue >= 2 && dealerValue <= 9) ? 'D' : 'H';
            if (playerTotal == 11) return (dealerValue >= 2 && dealerValue <= 10) ? 'D' : 'H';
            if (playerTotal == 12) return (dealerValue >= 4 && dealerValue <= 6) ? 'S' : 'H';
            if (playerTotal >= 13 && playerTotal <= 16) return (dealerValue >= 2 && dealerValue <= 6) ? 'S' : 'H';

            return 'S';
        }



    }

    class Card
    {
        private string suit;
        private string rank;
        private int numericValue;


        public string getSuit()
        {
            return suit;
        }

        public void setSuit(string value)
        {
            suit = value;
        }

        public string getRank()
        {
            return rank;
        }

        public void setRank(string value)
        {
            rank = value;
        }

        public int getNumericValue()
        {
            return numericValue;
        }

        public void setNumericValue(int value)
        {
            numericValue = value;
        }
    }
}
