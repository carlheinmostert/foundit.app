// Google Places Autocomplete interop for Blazor
window.googlePlaces = {
    _instances: {},

    init: async function (inputId, dotNetRef) {
        var input = document.getElementById(inputId);
        if (!input) {
            console.warn('[GooglePlaces] Input not found:', inputId);
            return;
        }

        // Prevent duplicate init
        if (this._instances[inputId]) {
            google.maps.event.clearInstanceListeners(this._instances[inputId]);
        }

        // Use importLibrary for the async-loaded API
        try {
            var { Autocomplete } = await google.maps.importLibrary('places');

            var autocomplete = new Autocomplete(input, {
                types: ['address'],
                componentRestrictions: { country: 'za' },
                fields: ['address_components', 'formatted_address']
            });

            autocomplete.addListener('place_changed', function () {
                var place = autocomplete.getPlace();
                console.log('[GooglePlaces] place_changed fired', place);

                if (!place) {
                    console.warn('[GooglePlaces] No place returned');
                    return;
                }

                var street = '';
                var city = '';
                var province = '';
                var postalCode = '';

                if (place.address_components) {
                    var components = {};
                    place.address_components.forEach(function (c) {
                        c.types.forEach(function (t) { components[t] = c.long_name; });
                    });

                    street = [
                        components['street_number'] || '',
                        components['route'] || ''
                    ].filter(Boolean).join(' ');

                    var sublocality = components['sublocality_level_1'] || components['sublocality'] || '';
                    if (sublocality && street) street += ', ' + sublocality;
                    else if (sublocality) street = sublocality;

                    city = components['locality'] || components['administrative_area_level_2'] || '';
                    province = components['administrative_area_level_1'] || '';
                    postalCode = components['postal_code'] || '';
                }

                if (!street && place.formatted_address) {
                    street = place.formatted_address;
                }

                console.log('[GooglePlaces] Invoking OnPlaceSelected:', { street: street, city: city, province: province, postalCode: postalCode });

                dotNetRef.invokeMethodAsync('OnPlaceSelected', {
                    street: street,
                    city: city,
                    province: province,
                    postalCode: postalCode
                });
            });

            this._instances[inputId] = autocomplete;
            console.log('[GooglePlaces] Initialized on', inputId);
        } catch (err) {
            console.error('[GooglePlaces] Failed to init:', err);
        }
    },

    dispose: function (inputId) {
        if (this._instances[inputId]) {
            google.maps.event.clearInstanceListeners(this._instances[inputId]);
            delete this._instances[inputId];
        }
    }
};
