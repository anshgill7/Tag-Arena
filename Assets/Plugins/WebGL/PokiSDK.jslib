mergeInto(LibraryManager.library, {
    Poki_Init: function () {
        if (typeof PokiSDK !== "undefined") {
            PokiSDK.init().then(function () {
                console.log("PokiSDK initialized");
            }).catch(function () {
                console.log("PokiSDK adblock or init error");
            });
        }
    },
    Poki_GameplayStart: function () {
        if (typeof PokiSDK !== "undefined") {
            PokiSDK.gameplayStart();
        }
    },
    Poki_GameplayStop: function () {
        if (typeof PokiSDK !== "undefined") {
            PokiSDK.gameplayStop();
        }
    },
    Poki_CommercialBreak: function (goNamePtr, callbackPtr) {
        var goName = UTF8ToString(goNamePtr);
        var callback = UTF8ToString(callbackPtr);
        if (typeof PokiSDK !== "undefined") {
            PokiSDK.commercialBreak().then(function () {
                SendMessage(goName, callback);
            });
        } else {
            SendMessage(goName, callback);
        }
    },
    Poki_HappyTime: function () {
        if (typeof PokiSDK !== "undefined") {
            PokiSDK.happyTime();
        }
    }
});
