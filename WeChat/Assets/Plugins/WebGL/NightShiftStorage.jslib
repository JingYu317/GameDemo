mergeInto(LibraryManager.library, {
    $NightShiftStorage: {
        host: function () {
            if (typeof tt !== 'undefined' && tt && typeof tt.getStorageSync === 'function' && typeof tt.setStorageSync === 'function') return tt;
            if (typeof wx !== 'undefined' && wx && typeof wx.getStorageSync === 'function' && typeof wx.setStorageSync === 'function') return wx;
            return null;
        }
    },
    NightShiftReadSlot__deps: ['$NightShiftStorage'],
    NightShiftReadSlot: function (keyPtr) {
        try {
            var key = UTF8ToString(keyPtr);
            var host = NightShiftStorage.host();
            var value = host ? host.getStorageSync(key) : (typeof localStorage !== 'undefined' ? localStorage.getItem(key) : null);
            if (typeof value !== 'string' || !value) return 0;
            var bytes = lengthBytesUTF8(value) + 1;
            var buffer = _malloc(bytes);
            stringToUTF8(value, buffer, bytes);
            return buffer;
        } catch (err) {
            return 0;
        }
    },
    NightShiftWriteSlot__deps: ['$NightShiftStorage'],
    NightShiftWriteSlot: function (keyPtr, valuePtr) {
        try {
            var key = UTF8ToString(keyPtr);
            var value = UTF8ToString(valuePtr);
            var host = NightShiftStorage.host();
            if (host) host.setStorageSync(key, value);
            else if (typeof localStorage !== 'undefined') localStorage.setItem(key, value);
            else return 0;
            return 1;
        } catch (err) {
            return 0;
        }
    }
});
