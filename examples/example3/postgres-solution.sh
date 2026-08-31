#
# This example sets up a tada solution and adds the following services
# organisation, user, product, customer and order.
# 
# NOTE The entities, domain requests and responses don't have any properties
#
# To use copy this script into an empty folder and execute.

tada new Example3 --dbtype postgres
tada add service Organisation --entity 
# tada add service User --entity
# tada add service Product --entity
# tada add service Customer --entity
# tada add service Order --entity

# add a db migration called Initial
just setup
just add-migration Initial
just update-database

# start the app
# tada app serve

# Next Steps
# Add properties to the database properties
# Add properties to the domain service models
# Update the mappings between the models and entities in the DbMappings classes.