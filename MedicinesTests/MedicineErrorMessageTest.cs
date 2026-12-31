using Medicines.Enums;
using Medicines.Interfaces;
using Medicines.Utils;
using Moq;

namespace MedicinesTests
{
    public class MedicineErrorMessageTest
    {
        private const long UserId = 1;

        private readonly Mock<IMedicinesService> _medicinesService = new();

        private void SetupSimilarNames(Result<IEnumerable<string>, EMedicinesStatusCode> result)
            => _medicinesService.Setup(m => m.GetSimilarMedicineNamesAsync("dipirina", UserId)).ReturnsAsync(result);

        [Fact]
        public async Task GetAsyncNotFoundWithSuggestionsTest()
        {
            SetupSimilarNames(Result<IEnumerable<string>, EMedicinesStatusCode>.Success(["dipirona", "aspirina"]));

            var message = await MedicineErrorMessage.GetAsync(EMedicinesStatusCode.MEDICINE_NOT_FOUND, "dipirina", UserId, _medicinesService.Object);

            Assert.Equal("o remédio dipirina não foi encontrado.\nVocê quis dizer:\n1. dipirona\n2. aspirina", message);
        }

        [Fact]
        public async Task GetAsyncNotFoundWithoutSuggestionsTest()
        {
            SetupSimilarNames(Result<IEnumerable<string>, EMedicinesStatusCode>.Success([]));

            var message = await MedicineErrorMessage.GetAsync(EMedicinesStatusCode.MEDICINE_NOT_FOUND, "dipirina", UserId, _medicinesService.Object);

            Assert.Equal("Remédio dipirina não encontrado.", message);
        }

        [Fact]
        public async Task GetAsyncNotFoundWithSuggestionsErrorTest()
        {
            SetupSimilarNames(Result<IEnumerable<string>, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.MEDICINE_LIST_ERROR));

            var message = await MedicineErrorMessage.GetAsync(EMedicinesStatusCode.MEDICINE_NOT_FOUND, "dipirina", UserId, _medicinesService.Object);

            Assert.Equal("Remédio dipirina não encontrado.", message);
        }

        [Theory]
        [InlineData(EMedicinesStatusCode.MEDICINE_DELETE_ERROR)]
        [InlineData(EMedicinesStatusCode.MEDICINE_GET_ERROR)]
        [InlineData(EMedicinesStatusCode.SCHEDULE_NOT_FOUND)]
        [InlineData(EMedicinesStatusCode.PILLS_BELOW_ZERO)]
        public async Task GetAsyncOtherErrorsDontSuggestTest(EMedicinesStatusCode error)
        {
            var message = await MedicineErrorMessage.GetAsync(error, "dipirina", UserId, _medicinesService.Object);

            Assert.Equal(MedicinesStatusCodeTranslator.TranslateStatusCode(error, "dipirina"), message);
            _medicinesService.Verify(m => m.GetSimilarMedicineNamesAsync(It.IsAny<string>(), It.IsAny<long>()), Times.Never);
        }
    }
}
