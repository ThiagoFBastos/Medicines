using Medicines.Enums;
using Medicines.Interfaces;

namespace Medicines.Utils
{
    public static class MedicineErrorMessage
    {
        /// <summary>
        /// Message that explains the error to the user. When the medicine isn't found, it suggests the user's medicines with similar names.
        /// </summary>
        public static async Task<string> GetAsync(EMedicinesStatusCode error, string medicine, long userId, IMedicinesService medicinesService)
        {
            var errorDetails = MedicinesStatusCodeTranslator.TranslateStatusCode(error, medicine);

            if (error != EMedicinesStatusCode.MEDICINE_NOT_FOUND)
                return errorDetails;

            var similarResult = await medicinesService.GetSimilarMedicineNamesAsync(medicine, userId);
            var names = similarResult.Value?.ToList() ?? [];

            if (names.Count == 0)
                return errorDetails;

            var suggestions = string.Join("\n", names.Select((name, index) => $"{index + 1}. {name}"));

            return $"o remédio {medicine} não foi encontrado.\nVocê quis dizer:\n{suggestions}";
        }
    }
}
