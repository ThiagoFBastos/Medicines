using Medicines.Enums;
using Medicines.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Medicines.Utils
{
    public static class MedicinesStatusCodeTranslator
    {
        public static string TranslateStatusCode(EMedicinesStatusCode statusCode, string? name)
        {
            return statusCode switch
            {
                EMedicinesStatusCode.MEDICINE_ALREADY_EXISTS => $"O remédio {name} já existe.",
                EMedicinesStatusCode.MEDICINE_DATA_INVALID => $"Os dados do remédio {name} são inválidos.",
                EMedicinesStatusCode.SUCCESS => $"Operação realizada com sucesso para o remédio {name}.",
                EMedicinesStatusCode.MEDICINE_ADD_ERROR => $"Erro ao adicionar o remédio {name}.",
                EMedicinesStatusCode.MEDICINE_UPDATE_ERROR => $"Erro ao atualizar o remédio {name}.",
                EMedicinesStatusCode.MEDICINE_DELETE_ERROR => $"Erro ao deletar o remédio {name}.",
                EMedicinesStatusCode.MEDICINE_NOT_FOUND => $"Remédio {name} não encontrado.",
                EMedicinesStatusCode.MEDICINE_LIST_ERROR => $"Erro ao listar os remédios.",
                EMedicinesStatusCode.MEDICINE_GET_ERROR => $"Erro ao obter o remédio {name}.",
                EMedicinesStatusCode.SCHEDULE_ALREADY_EXISTS => $"O remédio {name} já possui esse horário.",
                EMedicinesStatusCode.SCHEDULE_NOT_FOUND => $"O remédio {name} não possui esse horário.",
                EMedicinesStatusCode.SCHEDULE_LAST_ONE => $"Esse é o único horário do remédio {name}. Use /schedule para trocá-lo ou /remove para remover o remédio.",
                EMedicinesStatusCode.SCHEDULE_AMBIGUOUS => $"O remédio {name} possui mais de um horário. Informe qual deseja trocar: /schedule {name} [horário atual] [novo horário]",
                EMedicinesStatusCode.PILLS_PER_OPERATION_EXCEEDED => $"Só é possível informar até {MedicinesService.MaxPillsPerOperation} comprimidos por vez.",
                EMedicinesStatusCode.PILLS_BELOW_ZERO => $"A operação não foi realizada: o total de comprimidos do remédio {name} ficaria menor que zero.",
                EMedicinesStatusCode.PILLS_LIMIT_EXCEEDED => $"A operação não foi realizada: o total de comprimidos do remédio {name} ultrapassaria o limite máximo de {int.MaxValue}.",
                EMedicinesStatusCode.PILLS_NEGATIVE => "A quantidade de comprimidos deve ser um número não-negativo (zero ou maior).",
                _ => "Código de status desconhecido."
            };
        }
    }
}
