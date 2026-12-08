using Microsoft.AspNetCore.Http;

namespace EventHub.Web.Models;

public sealed record ErrorViewModel(int StatusCode, string? RequestId = null)
{
    public string Title => StatusCode switch
    {
        StatusCodes.Status400BadRequest => "Невалидна заявка",
        StatusCodes.Status403Forbidden => "Отказан достъп",
        StatusCodes.Status404NotFound => "Страницата не е намерена",
        StatusCodes.Status500InternalServerError => "Вътрешна сървърна грешка",
        _ => "Заявката не може да бъде изпълнена"
    };

    public string Description => StatusCode switch
    {
        StatusCodes.Status400BadRequest => "Не успяхме да обработим заявката. Отворете страницата отново и опитайте пак.",
        StatusCodes.Status403Forbidden => "Профилът ви няма права за достъп до тази страница. Можете да продължите към публичния каталог.",
        StatusCodes.Status404NotFound => "Възможно е адресът да е променен или събитието вече да не е достъпно. Потърсете предстоящи събития в каталога.",
        StatusCodes.Status500InternalServerError => "Възникна проблем при обработката на заявката. Опитайте отново след малко.",
        _ => "Върнете се към началната страница или разгледайте предстоящите събития."
    };

    public bool ShowRequestId =>
        StatusCode == StatusCodes.Status500InternalServerError && !string.IsNullOrWhiteSpace(RequestId);
}
