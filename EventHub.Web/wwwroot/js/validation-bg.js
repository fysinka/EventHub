"use strict";

Object.assign(jQuery.validator.messages, {
    required: "Полето е задължително.",
    remote: "Проверете въведената стойност.",
    email: "Въведете валиден имейл адрес.",
    url: "Въведете валиден URL адрес.",
    date: "Въведете валидна дата.",
    dateISO: "Въведете валидна дата.",
    number: "Въведете число.",
    digits: "Използвайте само цифри.",
    equalTo: "Стойностите трябва да съвпадат.",
    maxlength: jQuery.validator.format("Въведете най-много {0} символа."),
    minlength: jQuery.validator.format("Въведете поне {0} символа."),
    rangelength: jQuery.validator.format("Въведете между {0} и {1} символа."),
    range: jQuery.validator.format("Въведете стойност между {0} и {1}."),
    max: jQuery.validator.format("Въведете стойност до {0}."),
    min: jQuery.validator.format("Въведете стойност поне {0}."),
    step: jQuery.validator.format("Въведете стойност със стъпка {0}.")
});
