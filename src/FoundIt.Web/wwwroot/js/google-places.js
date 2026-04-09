// Google Places Autocomplete interop for Blazor
window.googlePlaces = {
    _instances: {},

    init: function (inputId, dotNetRef) {
        // Wait for Google Maps to be ready
        if (!window.google || !window.google.maps || !window.google.maps.places) {
            // Retry after a short delay (script loading async)
            setTimeout(function () { window.googlePlaces.init(inputId, dotNetRef); }, 500);
            return;
        }

        var input = document.getElementById(inputId);
        if (!input) {
            console.warn('[GooglePlaces] Input not found:', inputId);
            return;
        }

        // Prevent duplicate init
        if (this._instances[inputId]) {
            google.maps.event.clearInstanceListeners(this._instances[inputId]);
        }

        var autocomplete = new google.maps.places.Autocomplete(input, {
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

            // If user typed and hit enter without selecting, place has no address_components
            // Use formatted_address as fallback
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
    },

    dispose: function (inputId) {
        if (this._instances[inputId]) {
            google.maps.event.clearInstanceListeners(this._instances[inputId]);
            delete this._instances[inputId];
        }
    }
};
