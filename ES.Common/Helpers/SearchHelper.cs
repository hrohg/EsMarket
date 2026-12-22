using Microsoft.Expression.Interactivity.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace ES.Common.Helpers
{
    public class SearchHelper
    {
        public static bool HasKey(IList<string> list, string key)
        {
            if (list == null || string.IsNullOrWhiteSpace(key)) return true;

            // Split the key into words (tokens)
            var keyTokens = key.ToLower().Split(' ', ',', ';', ':', '/', '\\');

            double matchThreshold = 1.0; // Threshold for fuzzy matching (adjust as needed)

            return keyTokens.All(token => list.Any(item => item != null && item.IndexOf(token, StringComparison.CurrentCultureIgnoreCase) >= 0));
            // Go through each item in the list
            foreach (var item in list)
            {
                if (item == null) continue;


                foreach (var token in keyTokens)
                {

                    if (token == null) continue;
                    // string itemLower = item.ToLower();

                    // Calculate similarity between the key and item
                    double similarity = CalculateSimilarity(item.ToLower(), token);

                    // If the similarity exceeds the threshold, return true
                    if (similarity >= matchThreshold)
                    {
                        return true;
                    }
                }
            }

            return false; // Return false if no match is found
        }

        // Function to calculate similarity between two strings using Levenshtein distance
        private static double CalculateSimilarity(string str1, string str2)
        {
            int distance = LevenshteinDistance(str1, str2);
            int maxLength = Math.Max(str1.Length, str2.Length);

            // Return similarity as a percentage (1 means identical, 0 means no similarity)
            return 1.0 - (double)distance / maxLength;
        }

        // Levenshtein distance algorithm
        private static int LevenshteinDistance(string str1, string str2)
        {
            int len1 = str1.Length;
            int len2 = str2.Length;

            // Create a matrix to store the distances
            var matrix = new int[len1 + 1, len2 + 1];

            // Initialize the first row and column
            for (int i = 0; i <= len1; matrix[i, 0] = i++) { }
            for (int j = 0; j <= len2; matrix[0, j] = j++) { }

            // Fill the matrix
            for (int i = 1; i <= len1; i++)
            {
                for (int j = 1; j <= len2; j++)
                {
                    int cost = (str1[i - 1] == str2[j - 1]) ? 0 : 1;
                    matrix[i, j] = Math.Min(Math.Min(matrix[i - 1, j] + 1, matrix[i, j - 1] + 1), matrix[i - 1, j - 1] + cost);
                }
            }

            return matrix[len1, len2];
        }
    }
}
