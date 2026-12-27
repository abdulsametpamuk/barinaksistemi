// jQuery Validate varsayılan mesajlarının Türkçesi.
// (HTML'deki max/min/required gibi niteliklerden üretilen tarayıcı tarafı uyarılar.)
(function ($) {
    if (!$ || !$.validator) return;

    $.extend($.validator.messages, {
        required: "Bu alan zorunludur.",
        remote: "Lütfen bu alanı düzeltin.",
        email: "Geçerli bir e-posta adresi girin.",
        url: "Geçerli bir web adresi girin.",
        date: "Geçerli bir tarih girin.",
        dateISO: "Geçerli bir tarih girin (YYYY-AA-GG).",
        number: "Geçerli bir sayı girin.",
        digits: "Sadece rakam girin.",
        equalTo: "Aynı değeri tekrar girin.",
        maxlength: $.validator.format("En fazla {0} karakter girebilirsiniz."),
        minlength: $.validator.format("En az {0} karakter girmelisiniz."),
        rangelength: $.validator.format("{0} ile {1} karakter arasında bir değer girin."),
        range: $.validator.format("{0} ile {1} arasında bir değer girin."),
        step: $.validator.format("{0} değerinin katlarından birini girin."),
        max: function (deger, eleman) {
            return eleman && eleman.type === "date"
                ? "Tarih " + tarihTr(deger) + " veya öncesi olmalıdır."
                : $.validator.format("{0} veya daha küçük bir değer girin.")(deger);
        },
        min: function (deger, eleman) {
            return eleman && eleman.type === "date"
                ? "Tarih " + tarihTr(deger) + " veya sonrası olmalıdır."
                : $.validator.format("{0} veya daha büyük bir değer girin.")(deger);
        }
    });

    // "2026-12-05" -> "05.12.2026"
    function tarihTr(iso) {
        var p = String(iso).split("-");
        return p.length === 3 ? p[2] + "." + p[1] + "." + p[0] : iso;
    }
})(window.jQuery);
