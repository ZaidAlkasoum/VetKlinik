// İstemci tarafı doğrulama (jQuery Validation) ayarları.
// Türkçede ondalık ayırıcı virgüldür ("4,5"). jQuery Validation ise varsayılan olarak "4.5" bekler.
// Bu yüzden sayı ve aralık kontrollerini virgülü de kabul edecek şekilde değiştiriyoruz.
(function ($) {
    if (!$ || !$.validator) return;

    function sayiyaCevir(deger) {
        return parseFloat(String(deger).replace(',', '.'));
    }

    $.validator.methods.number = function (deger, eleman) {
        return this.optional(eleman) || /^-?\d+([.,]\d+)?$/.test(deger);
    };

    $.validator.methods.range = function (deger, eleman, sinir) {
        var sayi = sayiyaCevir(deger);
        return this.optional(eleman) || (sayi >= sinir[0] && sayi <= sinir[1]);
    };

    // Tarih kutularında (type="date") değer "yyyy-MM-dd" metnidir; metin olarak karşılaştırmak doğru sonucu verir.
    $.validator.methods.min = function (deger, eleman, sinir) {
        if (eleman.type === 'date') return this.optional(eleman) || deger >= sinir;
        return this.optional(eleman) || sayiyaCevir(deger) >= sinir;
    };

    $.validator.methods.max = function (deger, eleman, sinir) {
        if (eleman.type === 'date') return this.optional(eleman) || deger <= sinir;
        return this.optional(eleman) || sayiyaCevir(deger) <= sinir;
    };

    // Kullanıcı "4.5" yazdıysa sunucuya "4,5" olarak gönder (sunucu Türkçe kültürle çalışıyor).
    $(document).on('submit', 'form', function () {
        $(this).find('input[type="text"][data-val-number]').each(function () {
            this.value = this.value.replace('.', ',');
        });
    });
})(window.jQuery);

// Silme gibi geri alınamayan işlemlerden önce onay iste: <form data-onay="Emin misiniz?">
document.addEventListener('submit', function (olay) {
    var form = olay.target;
    var mesaj = form.getAttribute && form.getAttribute('data-onay');
    if (mesaj && !window.confirm(mesaj)) {
        olay.preventDefault();
    }
});
