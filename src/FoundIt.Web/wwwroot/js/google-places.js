// Google Places Autocomplete interop for Blazor — uses NEW Places API
// (PlaceAutocompleteElement) to avoid the legacy "do you own this website?" prompt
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
            this.dispose(inputId);
        }

        try {
            // Load the NEW places library
            var { PlaceAutocompleteElement } = await google.maps.importLibrary('places');

            // Create the new PlaceAutocompleteElement
            var pac = new PlaceAutocompleteElement({
                includedRegionCodes: ['za'],
            });
            pac.id = inputId + '-pac';

            // Copy the existing input's placeholder
            pac.setAttribute('placeholder', input.placeholder || 'Start typing your address');

            // Hide the old input and insert the new element next to it
            input.style.display = 'none';
            input.parentNode.insertBefore(pac, input.nextSibling);

            // Apply the same visual class as the input
            pac.className = input.className;

            // Listen for place selection
            pac.addEventListener('gmp-select', async function (event) {
                try {
                    console.log('[GooglePlaces] gmp-select fired', event);
                    var place = event.placePrediction.toPlace();
                    var result = await place.fetchFields({
                        fields: ['addressComponents', 'formattedAddress']
                    });
                    // fetchFields mutates place AND returns { place }. Use whichever has data.
                    if (result && result.place) place = result.place;

                    console.log('[GooglePlaces] place selected', place, 'components:', place.addressComponents);

                    var street = '';
                    var city = '';
                    var province = '';
                    var postalCode = '';

                    var components = {};
                    if (place.addressComponents) {
                        place.addressComponents.forEach(function (c) {
                            c.types.forEach(function (t) { components[t] = c.longText; });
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

                    if (!street && place.formattedAddress) {
                        street = place.formattedAddress;
                    }

                    console.log('[GooglePlaces] Invoking OnPlaceSelected:', { street, city, province, postalCode });

                    dotNetRef.invokeMethodAsync('OnPlaceSelected', {
                        street: street,
                        city: city,
                        province: province,
                        postalCode: postalCode
                    });
                } catch (err) {
                    console.error('[GooglePlaces] Failed to fetch place details:', err);
                }
            });

            this._instances[inputId] = { pac: pac, input: input };
            console.log('[GooglePlaces] Initialized (new API) on', inputId);
        } catch (err) {
            console.error('[GooglePlaces] Failed to init:', err);
        }
    },

    dispose: function (inputId) {
        var inst = this._instances[inputId];
        if (inst) {
            if (inst.pac && inst.pac.parentNode) {
                inst.pac.parentNode.removeChild(inst.pac);
            }
            if (inst.input) {
                inst.input.style.display = '';
            }
            delete this._instances[inputId];
        }
    }
};
